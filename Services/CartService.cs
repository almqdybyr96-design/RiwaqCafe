using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using RiwaqCafe.Data;
using RiwaqCafe.ViewModels;

namespace RiwaqCafe.Services;

public interface ICartService
{
    IReadOnlyList<CartItem> GetItems();
    int Count { get; }
    Task<CartResult> AddAsync(int productId, int quantity, IEnumerable<int>? addonIds);
    CartResult ChangeQuantity(string key, int delta);
    CartResult SetQuantity(string key, int quantity);
    CartResult Remove(string key);
    Task<CartResult> UpdateAddonsAsync(string key, IEnumerable<int>? addonIds);
    void Clear();
    Task<CartViewModel> BuildAsync();
}

/// <summary>Result of a cart operation. MessageKey is a SharedResource key.</summary>
public record CartResult(bool Success, string MessageKey);

/// <summary>Shopping cart stored as JSON in the ASP.NET Core Session.</summary>
public class CartService : ICartService
{
    public const int MaxQuantityPerLine = 50;
    private const string SessionKey = "Riwaq.Cart";

    private readonly IHttpContextAccessor _http;
    private readonly CafeDbContext _db;

    public CartService(IHttpContextAccessor http, CafeDbContext db)
    {
        _http = http;
        _db = db;
    }

    private ISession Session => _http.HttpContext?.Session
        ?? throw new InvalidOperationException("Session is not available.");

    public IReadOnlyList<CartItem> GetItems() => Load();

    public int Count => Load().Sum(i => i.Quantity);

    public async Task<CartResult> AddAsync(int productId, int quantity, IEnumerable<int>? addonIds)
    {
        if (quantity < 1 || quantity > MaxQuantityPerLine)
        {
            return new CartResult(false, "Cart_InvalidQuantity");
        }

        var product = await _db.Products
            .AsNoTracking()
            .Include(p => p.Addons)
            .FirstOrDefaultAsync(p => p.ProductId == productId);

        if (product == null)
        {
            return new CartResult(false, "Cart_ProductNotFound");
        }

        if (!product.IsAvailable)
        {
            return new CartResult(false, "Cart_ProductUnavailable");
        }

        // Keep only add-ons that really belong to this product.
        var validAddonIds = (addonIds ?? Enumerable.Empty<int>())
            .Where(id => product.Addons.Any(a => a.AddonId == id))
            .Distinct()
            .OrderBy(id => id)
            .ToList();

        var items = Load();
        var key = CartItem.BuildKey(productId, validAddonIds);
        var existing = items.FirstOrDefault(i => i.Key == key);
        if (existing != null)
        {
            existing.Quantity = Math.Min(MaxQuantityPerLine, existing.Quantity + quantity);
        }
        else
        {
            items.Add(new CartItem { ProductId = productId, Quantity = quantity, AddonIds = validAddonIds });
        }

        Save(items);
        return new CartResult(true, "Cart_Added");
    }

    public CartResult ChangeQuantity(string key, int delta)
    {
        var items = Load();
        var item = items.FirstOrDefault(i => i.Key == key);
        if (item == null)
        {
            return new CartResult(false, "Cart_ItemNotFound");
        }

        return SetQuantity(key, item.Quantity + delta);
    }

    public CartResult SetQuantity(string key, int quantity)
    {
        var items = Load();
        var item = items.FirstOrDefault(i => i.Key == key);
        if (item == null)
        {
            return new CartResult(false, "Cart_ItemNotFound");
        }

        if (quantity <= 0)
        {
            items.Remove(item);
            Save(items);
            return new CartResult(true, "Cart_Removed");
        }

        item.Quantity = Math.Min(MaxQuantityPerLine, quantity);
        Save(items);
        return new CartResult(true, "Cart_Updated");
    }

    public CartResult Remove(string key)
    {
        var items = Load();
        var removed = items.RemoveAll(i => i.Key == key);
        Save(items);
        return removed > 0 ? new CartResult(true, "Cart_Removed") : new CartResult(false, "Cart_ItemNotFound");
    }

    public async Task<CartResult> UpdateAddonsAsync(string key, IEnumerable<int>? addonIds)
    {
        var items = Load();
        var item = items.FirstOrDefault(i => i.Key == key);
        if (item == null)
        {
            return new CartResult(false, "Cart_ItemNotFound");
        }

        var productAddonIds = await _db.ProductAddons
            .Where(a => a.ProductId == item.ProductId)
            .Select(a => a.AddonId)
            .ToListAsync();

        var newAddonIds = (addonIds ?? Enumerable.Empty<int>())
            .Where(productAddonIds.Contains)
            .Distinct()
            .OrderBy(id => id)
            .ToList();

        var newKey = CartItem.BuildKey(item.ProductId, newAddonIds);
        var duplicate = items.FirstOrDefault(i => i != item && i.Key == newKey);
        if (duplicate != null)
        {
            // Same product with the same extras already exists: merge the two lines.
            duplicate.Quantity = Math.Min(MaxQuantityPerLine, duplicate.Quantity + item.Quantity);
            items.Remove(item);
        }
        else
        {
            item.AddonIds = newAddonIds;
        }

        Save(items);
        return new CartResult(true, "Cart_Updated");
    }

    public void Clear() => Session.Remove(SessionKey);

    public async Task<CartViewModel> BuildAsync()
    {
        var items = Load();
        var vm = new CartViewModel();
        if (items.Count == 0)
        {
            return vm;
        }

        var productIds = items.Select(i => i.ProductId).Distinct().ToList();
        var products = await _db.Products
            .AsNoTracking()
            .Include(p => p.Addons)
            .Where(p => productIds.Contains(p.ProductId))
            .ToDictionaryAsync(p => p.ProductId);

        var changed = false;
        foreach (var item in items.ToList())
        {
            if (!products.TryGetValue(item.ProductId, out var product))
            {
                // Product was deleted by an administrator: drop it from the cart.
                items.Remove(item);
                changed = true;
                continue;
            }

            vm.Lines.Add(new CartLineViewModel
            {
                Key = item.Key,
                ProductId = product.ProductId,
                ProductName = product.ProductName,
                ImageUrl = product.ImageUrl,
                BasePrice = product.Price,
                Quantity = item.Quantity,
                IsAvailable = product.IsAvailable,
                Addons = product.Addons
                    .OrderBy(a => a.AdditionalPrice).ThenBy(a => a.AddonId)
                    .Select(a => new CartAddonViewModel
                    {
                        AddonId = a.AddonId,
                        Name = a.AddonName,
                        Price = a.AdditionalPrice,
                        Selected = item.AddonIds.Contains(a.AddonId)
                    })
                    .ToList()
            });
        }

        if (changed)
        {
            Save(items);
        }

        return vm;
    }

    private List<CartItem> Load()
    {
        var json = Session.GetString(SessionKey);
        if (string.IsNullOrEmpty(json))
        {
            return new List<CartItem>();
        }

        try
        {
            return JsonSerializer.Deserialize<List<CartItem>>(json) ?? new List<CartItem>();
        }
        catch (JsonException)
        {
            return new List<CartItem>();
        }
    }

    private void Save(List<CartItem> items) =>
        Session.SetString(SessionKey, JsonSerializer.Serialize(items));
}
