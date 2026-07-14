namespace PersonalFinanceTracker.Application.DTOs;

public sealed record ReportDto(
    DateTimeOffset FromUtc,
    DateTimeOffset ToUtc,
    decimal TotalIncome,
    decimal TotalExpenses,
    decimal NetSavings,
    decimal SavingsRate,
    decimal AverageDailySpending,
    IReadOnlyList<MetricPoint> Trend,
    IReadOnlyList<CategoryAmount> ExpenseByCategory,
    IReadOnlyList<TransactionDto> LargestTransactions);
