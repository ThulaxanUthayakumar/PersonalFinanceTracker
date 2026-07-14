using PersonalFinanceTracker.Domain.Common;

namespace PersonalFinanceTracker.Domain.Entities;

public sealed class UserPreference : AuditableEntity
{
    public required string UserId { get; set; }
    public string Currency { get; set; } = "USD";
    public string Language { get; set; } = "en";
    public string Theme { get; set; } = "system";
    public bool BudgetAlertsEnabled { get; set; } = true;
    public bool GoalAlertsEnabled { get; set; } = true;
    public bool MonthlyReminderEnabled { get; set; } = true;
}
