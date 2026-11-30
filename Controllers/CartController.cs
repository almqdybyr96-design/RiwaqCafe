using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using RiwaqCafe.Services;

namespace RiwaqCafe.Controllers;

public class CartController : Controller
{
    private readonly ICartService _cart;
    private readonly IStringLocalizer<SharedResource> _L;

    public CartController(ICartService cart, IStringLocalizer<SharedResource> localizer)
    {
        _cart = cart;
        _L = localizer;
    }

    private bool IsAjax => Request.Headers["X-Requested-With"] == "XMLHttpRequest";

    public async Task<IActionResult> Index()
    {
        var vm = await _cart.BuildAsync();
        return View(vm);
    }

    [HttpGet]
    public IActionResult Count() => Json(new { count = _cart.Count });

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Add(int productId, int quantity = 1, int[]? addonIds = null, string? returnUrl = null)
    {
        var result = await _cart.AddAsync(productId, quantity, addonIds);
        if (IsAjax)
        {
            return Json(new { success = result.Success, message = _L[result.MessageKey].Value, count = _cart.Count });
        }

        TempData[result.Success ? "Success" : "Error"] = _L[result.MessageKey].Value;
        return LocalRedirect(!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl) ? returnUrl : Url.Action(nameof(Index))!);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> ChangeQuantity(string key, int delta) =>
        Respond(_cart.ChangeQuantity(key, Math.Clamp(delta, -1, 1)));

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> SetQuantity(string key, int quantity) =>
        Respond(_cart.SetQuantity(key, quantity));

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> Remove(string key) => Respond(_cart.Remove(key));

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateAddons(string key, int[]? addonIds) =>
        await Respond(await _cart.UpdateAddonsAsync(key, addonIds));

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Clear()
    {
        _cart.Clear();
        TempData["Success"] = _L["Cart_Cleared"].Value;
        return RedirectToAction(nameof(Index));
    }

    /// <summary>AJAX calls get the re-rendered cart (totals recalculated on the server); normal posts are redirected.</summary>
    private async Task<IActionResult> Respond(CartResult result)
    {
        if (IsAjax)
        {
            var vm = await _cart.BuildAsync();
            Response.Headers["X-Cart-Count"] = vm.ItemCount.ToString();
            if (!result.Success)
            {
                Response.Headers["X-Cart-Message"] = Uri.EscapeDataString(_L[result.MessageKey].Value);
            }
            return PartialView("_CartContent", vm);
        }

        if (!result.Success)
        {
            TempData["Error"] = _L[result.MessageKey].Value;
        }
        return RedirectToAction(nameof(Index));
    }
}
