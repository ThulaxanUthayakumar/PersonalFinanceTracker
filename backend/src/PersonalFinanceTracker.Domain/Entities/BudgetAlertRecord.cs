using PersonalFinanceTracker.Domain.Common;

namespace PersonalFinanceTracker.Domain.Entities;

public sealed class BudgetAlertRecord : AuditableEntity
{
    public Guid BudgetId { get; set; }
    public Budget? Budget { get; set; }
    public required string UserId { get; set; }
    public int ThresholdPercent { get; set; }
    public DateTimeOffset PeriodStartUtc { get; set; }
    public DateTimeOffset PeriodEndUtc { get; set; }
}
