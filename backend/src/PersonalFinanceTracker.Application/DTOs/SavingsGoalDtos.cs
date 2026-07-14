using PersonalFinanceTracker.Domain.Enums;

namespace PersonalFinanceTracker.Application.DTOs;

public sealed record SavingsContributionDto(
    Guid Id,
    decimal Amount,
    DateTimeOffset ContributionDateUtc,
    string? Notes,
    DateTimeOffset CreatedAtUtc);

public sealed record SavingsGoalDto(
    Guid Id,
    string Name,
    string? Description,
    decimal TargetAmount,
    decimal SavedAmount,
    decimal RemainingAmount,
    decimal ProgressPercent,
    string Currency,
    DateTimeOffset? TargetDateUtc,
    GoalStatus Status,
    string? Icon,
    IReadOnlyList<SavingsContributionDto> Contributions);

public sealed record UpsertSavingsGoalRequest(
    string Name,
    string? Description,
    decimal TargetAmount,
    string Currency,
    DateTimeOffset? TargetDateUtc,
    string? Icon);

public sealed record AddContributionRequest(
    decimal Amount,
    DateTimeOffset ContributionDateUtc,
    string? Notes);
