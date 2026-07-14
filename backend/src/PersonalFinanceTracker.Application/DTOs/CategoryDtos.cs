using PersonalFinanceTracker.Domain.Enums;

namespace PersonalFinanceTracker.Application.DTOs;

public sealed record CategoryDto(
    Guid Id,
    string Name,
    TransactionType Type,
    string? Icon,
    string? Color,
    bool IsSystem,
    bool IsActive);

public sealed record UpsertCategoryRequest(
    string Name,
    TransactionType Type,
    string? Icon,
    string? Color);
