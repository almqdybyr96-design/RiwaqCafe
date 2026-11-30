using RiwaqCafe.Models;

namespace RiwaqCafe.ViewModels;

public class DashboardStats
{
    public int TotalOrders { get; set; }
    public int NewOrders { get; set; }
    public int PendingOrders { get; set; }
    public int PreparingOrders { get; set; }
    public int ReadyOrders { get; set; }
    public int CompletedOrders { get; set; }
    public int CancelledOrders { get; set; }
    public decimal TotalSales { get; set; }
    public int LatestOrderId { get; set; }

    /// <summary>Changes whenever any order is added or changes status; used by AJAX polling.</summary>
    public string Signature { get; set; } = string.Empty;
}

public class DashboardViewModel
{
    public DashboardStats Stats { get; set; } = new();
    public List<Order> Orders { get; set; } = new();
    public OrderStatus? StatusFilter { get; set; }
}
