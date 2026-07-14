namespace PersonalFinanceTracker.Application.DTOs;

public sealed record MetricPoint(string Label, decimal Income, decimal Expenses, decimal Balance);
public sealed record CategoryAmount(Guid CategoryId, string CategoryName, decimal Amount);

public sealed record DashboardDto(
    decimal TotalIncome,
    decimal TotalExpenses,
    decimal TotalSavings,
    decimal CurrentBalance,
    decimal MonthlyIncome,
    decimal MonthlyExpenses,
    decimal SavingsRate,
    int UnreadNotifications,
    IReadOnlyList<CategoryAmount> TopExpenseCategories,
    IReadOnlyList<BudgetDto> Budgets,
    IReadOnlyList<SavingsGoalDto> Goals,
    IReadOnlyList<TransactionDto> RecentTransactions,
    IReadOnlyList<MetricPoint> MonthlyTrend);
