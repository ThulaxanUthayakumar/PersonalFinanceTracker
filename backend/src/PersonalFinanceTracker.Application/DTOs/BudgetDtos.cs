using PersonalFinanceTracker.Domain.Enums;

namespace PersonalFinanceTracker.Application.DTOs;

public sealed record BudgetDto(
    Guid Id,
    string Name,
    Guid? CategoryId,
    string? CategoryName,
    BudgetPeriodType PeriodType,
    DateTimeOffset StartDateUtc,
    DateTimeOffset EndDateUtc,
    decimal LimitAmount,
    decimal UsedAmount,
    decimal RemainingAmount,
    decimal ProgressPercent,
    string Currency,
    bool IsActive,
    IReadOnlyList<int> AlertThresholds);

public sealed record UpsertBudgetRequest(
    string Name,
    Guid? CategoryId,
    BudgetPeriodType PeriodType,
    DateTimeOffset StartDateUtc,
    DateTimeOffset EndDateUtc,
    decimal LimitAmount,
    string Currency,
    bool IsActive,
    IReadOnlyList<int>? AlertThresholds);
