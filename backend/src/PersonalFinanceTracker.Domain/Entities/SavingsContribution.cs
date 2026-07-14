using PersonalFinanceTracker.Domain.Common;

namespace PersonalFinanceTracker.Domain.Entities;

public sealed class SavingsContribution : AuditableEntity
{
    public Guid SavingsGoalId { get; set; }
    public SavingsGoal? SavingsGoal { get; set; }
    public required string UserId { get; set; }
    public decimal Amount { get; set; }
    public DateTimeOffset ContributionDateUtc { get; set; }
    public string? Notes { get; set; }
}
