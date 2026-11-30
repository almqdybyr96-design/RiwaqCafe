namespace RiwaqCafe.Models;

/// <summary>
/// Order life-cycle. Stored as text in SQL Server (see CafeDbContext).
/// New → Accepted (pending preparation) → Preparing → Ready → Completed, or Cancelled.
/// </summary>
public enum OrderStatus
{
    New = 0,
    Accepted = 1,
    Preparing = 2,
    Ready = 3,
    Completed = 4,
    Cancelled = 5
}
