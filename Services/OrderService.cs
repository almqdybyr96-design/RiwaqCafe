using Microsoft.EntityFrameworkCore;
using RiwaqCafe.Data;
using RiwaqCafe.Models;
using RiwaqCafe.ViewModels;

namespace RiwaqCafe.Services;

public interface IOrderService
{
    Task<Order> PlaceOrderAsync(IReadOnlyList<CartItem> items, string customerName, int tableNumber, string? notes);
    Task<string> GenerateOrderNumberAsync();
    Task<bool> ChangeStatusAsync(int orderId, OrderStatus newStatus);
    Task<DashboardStats> GetStatsAsync();
    IQueryable<Order> QueryWithDetails();
}

/// <summary>Thrown when the cart content is not valid for an order. MessageKey is a SharedResource key.</summary>
public class OrderValidationException : Exception
{
    public OrderValidationException(string messageKey) : base(messageKey)
    {
        MessageKey = messageKey;
    }

    public string MessageKey { get; }
}

public class OrderService : IOrderService
{
    private readonly CafeDbContext _db;
    private readonly CafeSettings _settings;

    public OrderService(CafeDbContext db, CafeSettings settings)
    {
        _db = db;
        _settings = settings;
    }

    /// <summary>Which statuses an employee may move an order to from its current status.</summary>
    public static IReadOnlyList<OrderStatus> NextStatuses(OrderStatus current) => current switch
    {
        OrderStatus.New => new[] { OrderStatus.Accepted, OrderStatus.Cancelled },
        OrderStatus.Accepted => new[] { OrderStatus.Preparing, OrderStatus.Cancelled },
        OrderStatus.Preparing => new[] { OrderStatus.Ready, OrderStatus.Cancelled },
        OrderStatus.Ready => new[] { OrderStatus.Completed },
        _ => Array.Empty<OrderStatus>()
    };

    public IQueryable<Order> QueryWithDetails() =>
        _db.Orders
            .Include(o => o.OrderDetails).ThenInclude(d => d.Product)
            .Include(o => o.OrderDetails).ThenInclude(d => d.OrderDetailAddons).ThenInclude(x => x.Addon)
            .AsSplitQuery();

    public async Task<Order> PlaceOrderAsync(IReadOnlyList<CartItem> items, string customerName, int tableNumber, string? notes)
    {
        if (items.Count == 0)
        {
            throw new OrderValidationException("Order_EmptyCart");
        }

        var productIds = items.Select(i => i.ProductId).Distinct().ToList();
        var products = await _db.Products
            .Include(p => p.Addons)
            .Where(p => productIds.Contains(p.ProductId))
            .ToDictionaryAsync(p => p.ProductId);

        var order = new Order
        {
            OrderNumber = await GenerateOrderNumberAsync(),
            CustomerName = customerName.Trim(),
            TableNumber = tableNumber,
            Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim(),
            OrderDate = _settings.Now(),
            OrderStatus = OrderStatus.New
        };

        foreach (var item in items)
        {
            if (!products.TryGetValue(item.ProductId, out var product))
            {
                throw new OrderValidationException("Order_ProductMissing");
            }

            if (!product.IsAvailable)
            {
                throw new OrderValidationException("Order_ProductUnavailable");
            }

            if (item.Quantity < 1 || item.Quantity > CartService.MaxQuantityPerLine)
            {
                throw new OrderValidationException("Cart_InvalidQuantity");
            }

            var addons = product.Addons.Where(a => item.AddonIds.Contains(a.AddonId)).ToList();
            if (addons.Count != item.AddonIds.Distinct().Count())
            {
                throw new OrderValidationException("Order_InvalidAddon");
            }

            var unitPrice = product.Price + addons.Sum(a => a.AdditionalPrice);
            var detail = new OrderDetail
            {
                ProductId = product.ProductId,
                Quantity = item.Quantity,
                UnitPrice = unitPrice,
                Subtotal = unitPrice * item.Quantity
            };

            foreach (var addon in addons)
            {
                detail.OrderDetailAddons.Add(new OrderDetailAddon
                {
                    AddonId = addon.AddonId,
                    AdditionalPrice = addon.AdditionalPrice
                });
            }

            order.OrderDetails.Add(detail);
        }

        order.TotalAmount = order.OrderDetails.Sum(d => d.Subtotal);

        if (order.TotalAmount <= 0)
        {
            throw new OrderValidationException("Order_InvalidTotal");
        }

        await using var transaction = await _db.Database.BeginTransactionAsync();
        _db.Orders.Add(order);
        await _db.SaveChangesAsync();
        await transaction.CommitAsync();

        return order;
    }

    /// <summary>Creates a unique, readable order number such as RW-261129-4821.</summary>
    public async Task<string> GenerateOrderNumberAsync()
    {
        var today = _settings.Now();
        for (var attempt = 0; attempt < 20; attempt++)
        {
            var number = $"RW-{today:yyMMdd}-{Random.Shared.Next(1000, 10000)}";
            if (!await _db.Orders.AnyAsync(o => o.OrderNumber == number))
            {
                return number;
            }
        }

        return $"RW-{today:yyMMdd}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}";
    }

    public async Task<bool> ChangeStatusAsync(int orderId, OrderStatus newStatus)
    {
        var order = await _db.Orders.FirstOrDefaultAsync(o => o.OrderId == orderId);
        if (order == null || !NextStatuses(order.OrderStatus).Contains(newStatus))
        {
            return false;
        }

        order.OrderStatus = newStatus;
        await _db.SaveChangesAsync();
        return true;
    }

    public async Task<DashboardStats> GetStatsAsync()
    {
        var counts = await _db.Orders
            .GroupBy(o => o.OrderStatus)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToListAsync();

        int CountOf(OrderStatus s) => counts.FirstOrDefault(c => c.Status == s)?.Count ?? 0;

        var totalSales = await _db.Orders
            .Where(o => o.OrderStatus == OrderStatus.Completed)
            .SumAsync(o => (decimal?)o.TotalAmount) ?? 0m;

        var latestId = await _db.Orders.MaxAsync(o => (int?)o.OrderId) ?? 0;

        var stats = new DashboardStats
        {
            NewOrders = CountOf(OrderStatus.New),
            PendingOrders = CountOf(OrderStatus.Accepted),
            PreparingOrders = CountOf(OrderStatus.Preparing),
            ReadyOrders = CountOf(OrderStatus.Ready),
            CompletedOrders = CountOf(OrderStatus.Completed),
            CancelledOrders = CountOf(OrderStatus.Cancelled),
            TotalOrders = counts.Sum(c => c.Count),
            TotalSales = totalSales,
            LatestOrderId = latestId
        };

        stats.Signature = string.Join("|", latestId, stats.NewOrders, stats.PendingOrders,
            stats.PreparingOrders, stats.ReadyOrders, stats.CompletedOrders, stats.CancelledOrders);

        return stats;
    }
}
