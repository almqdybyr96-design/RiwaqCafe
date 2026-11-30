using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;
using RiwaqCafe.Models;
using RiwaqCafe.Services;
using RiwaqCafe.ViewModels;

namespace RiwaqCafe.Areas.Admin.Controllers;

/// <summary>Employee dashboard: live order board with status workflow.</summary>
[Area("Admin")]
[Authorize(Roles = Roles.Staff)]
public class DashboardController : Controller
{
    private const int MaxRows = 100;
    private readonly IOrderService _orders;
    private readonly IStringLocalizer<SharedResource> _L;

    public DashboardController(IOrderService orders, IStringLocalizer<SharedResource> localizer)
    {
        _orders = orders;
        _L = localizer;
    }

    private bool IsAjax => Request.Headers["X-Requested-With"] == "XMLHttpRequest";

    public async Task<IActionResult> Index(OrderStatus? status)
    {
        var vm = new DashboardViewModel
        {
            Stats = await _orders.GetStatsAsync(),
            Orders = await LoadOrders(status),
            StatusFilter = status
        };
        return View(vm);
    }

    /// <summary>JSON polled every few seconds by dashboard.js.</summary>
    [HttpGet]
    public async Task<IActionResult> Summary()
    {
        var s = await _orders.GetStatsAsync();
        return Json(new
        {
            total = s.TotalOrders,
            @new = s.NewOrders,
            pending = s.PendingOrders,
            preparing = s.PreparingOrders,
            ready = s.ReadyOrders,
            completed = s.CompletedOrders,
            cancelled = s.CancelledOrders,
            totalSales = Lang.Price(s.TotalSales),
            latestOrderId = s.LatestOrderId,
            signature = s.Signature
        });
    }

    [HttpGet]
    public async Task<IActionResult> OrdersTable(OrderStatus? status)
    {
        return PartialView("_OrdersTable", await LoadOrders(status));
    }

    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var order = await _orders.QueryWithDetails().AsNoTracking().FirstOrDefaultAsync(o => o.OrderId == id);
        if (order == null)
        {
            return NotFound();
        }

        return View(order);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangeStatus(int id, OrderStatus status, string? returnUrl)
    {
        var ok = await _orders.ChangeStatusAsync(id, status);
        var message = ok ? _L["Dash_StatusChanged", _L["Status_" + status]].Value : _L["Dash_StatusNotAllowed"].Value;

        if (IsAjax)
        {
            return Json(new { success = ok, message });
        }

        TempData[ok ? "Success" : "Error"] = message;
        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
        {
            return LocalRedirect(returnUrl);
        }
        return RedirectToAction(nameof(Index));
    }

    private async Task<List<Order>> LoadOrders(OrderStatus? status)
    {
        var query = _orders.QueryWithDetails().AsNoTracking();
        if (status.HasValue)
        {
            query = query.Where(o => o.OrderStatus == status.Value);
        }

        return await query
            .OrderBy(o => o.OrderStatus == OrderStatus.New ? 0 : 1)
            .ThenByDescending(o => o.OrderDate)
            .ThenByDescending(o => o.OrderId)
            .Take(MaxRows)
            .ToListAsync();
    }
}
