using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;
using RiwaqCafe.Services;
using RiwaqCafe.ViewModels;

namespace RiwaqCafe.Controllers;

public class CheckoutController : Controller
{
    private const string MyOrdersKey = "Riwaq.MyOrders";

    private readonly ICartService _cart;
    private readonly IOrderService _orders;
    private readonly IStringLocalizer<SharedResource> _L;

    public CheckoutController(ICartService cart, IOrderService orders, IStringLocalizer<SharedResource> localizer)
    {
        _cart = cart;
        _orders = orders;
        _L = localizer;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var cart = await _cart.BuildAsync();
        if (cart.IsEmpty)
        {
            TempData["Error"] = _L["Order_EmptyCart"].Value;
            return RedirectToAction("Index", "Cart");
        }

        return View(new CheckoutViewModel { Cart = cart });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(CheckoutViewModel input)
    {
        input.Cart = await _cart.BuildAsync();

        if (input.Cart.IsEmpty)
        {
            TempData["Error"] = _L["Order_EmptyCart"].Value;
            return RedirectToAction("Index", "Cart");
        }

        if (input.Cart.HasUnavailable)
        {
            ModelState.AddModelError(string.Empty, _L["Order_ProductUnavailable"].Value);
        }

        // Server-side validation (Data Annotations) – required even if JavaScript is disabled.
        if (!ModelState.IsValid)
        {
            return View(input);
        }

        try
        {
            var order = await _orders.PlaceOrderAsync(_cart.GetItems(), input.CustomerName, input.TableNumber!.Value, input.Notes);
            _cart.Clear();
            RememberOrder(order.OrderNumber);
            return RedirectToAction(nameof(Confirmation), new { id = order.OrderNumber });
        }
        catch (OrderValidationException ex)
        {
            ModelState.AddModelError(string.Empty, _L[ex.MessageKey].Value);
            return View(input);
        }
    }

    /// <summary>Confirmation / tracking page – only visible in the browser session that placed the order.</summary>
    [HttpGet]
    public async Task<IActionResult> Confirmation(string id)
    {
        if (!MyOrders().Contains(id))
        {
            return NotFound();
        }

        var order = await _orders.QueryWithDetails().AsNoTracking().FirstOrDefaultAsync(o => o.OrderNumber == id);
        if (order == null)
        {
            return NotFound();
        }

        return View(order);
    }

    /// <summary>Polled by the confirmation page so the customer sees status changes made by employees.</summary>
    [HttpGet]
    public async Task<IActionResult> Status(string id)
    {
        if (!MyOrders().Contains(id))
        {
            return NotFound();
        }

        var status = await _orders.QueryWithDetails().AsNoTracking()
            .Where(o => o.OrderNumber == id)
            .Select(o => (Models.OrderStatus?)o.OrderStatus)
            .FirstOrDefaultAsync();

        if (status == null)
        {
            return NotFound();
        }

        return Json(new { status = status.ToString(), text = _L["Status_" + status].Value });
    }

    private List<string> MyOrders()
    {
        var json = HttpContext.Session.GetString(MyOrdersKey);
        return string.IsNullOrEmpty(json) ? new List<string>() : JsonSerializer.Deserialize<List<string>>(json) ?? new List<string>();
    }

    private void RememberOrder(string orderNumber)
    {
        var list = MyOrders();
        list.Add(orderNumber);
        HttpContext.Session.SetString(MyOrdersKey, JsonSerializer.Serialize(list.TakeLast(20).ToList()));
    }
}
