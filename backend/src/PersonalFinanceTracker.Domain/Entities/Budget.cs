using PersonalFinanceTracker.Domain.Common;
using PersonalFinanceTracker.Domain.Enums;

namespace PersonalFinanceTracker.Domain.Entities;

public sealed class Budget : AuditableEntity
{
    public required string UserId { get; set; }
    public required string Name { get; set; }
    public Guid? CategoryId { get; set; }
    public Category? Category { get; set; }
    public BudgetPeriodType PeriodType { get; set; }
    public DateTimeOffset StartDateUtc { get; set; }
    public DateTimeOffset EndDateUtc { get; set; }
    public decimal LimitAmount { get; set; }
    public string Currency { get; set; } = "USD";
    public bool IsActive { get; set; } = true;
    public string AlertThresholdsCsv { get; set; } = "50,75,90,100";
}
