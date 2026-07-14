using PersonalFinanceTracker.Domain.Common;
using PersonalFinanceTracker.Domain.Enums;

namespace PersonalFinanceTracker.Domain.Entities;

public sealed class SavingsGoal : AuditableEntity
{
    public required string UserId { get; set; }
    public required string Name { get; set; }
    public string? Description { get; set; }
    public decimal TargetAmount { get; set; }
    public string Currency { get; set; } = "USD";
    public DateTimeOffset? TargetDateUtc { get; set; }
    public GoalStatus Status { get; set; } = GoalStatus.Active;
    public string? Icon { get; set; }
    public ICollection<SavingsContribution> Contributions { get; set; } = new List<SavingsContribution>();
}
