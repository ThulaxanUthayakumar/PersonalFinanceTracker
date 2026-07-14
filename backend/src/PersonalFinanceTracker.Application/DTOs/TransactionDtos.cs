using PersonalFinanceTracker.Application.Common.Models;
using PersonalFinanceTracker.Domain.Enums;

namespace PersonalFinanceTracker.Application.DTOs;

public sealed record TransactionDto(
    Guid Id,
    Guid CategoryId,
    string CategoryName,
    TransactionType Type,
    decimal Amount,
    string Currency,
    DateTimeOffset TransactionDateUtc,
    string Description,
    string PaymentMethod,
    string? Notes,
    string? ReceiptPath,
    string? ReceiptOriginalName,
    string? ReceiptContentType,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset UpdatedAtUtc);

public sealed record UpsertTransactionRequest(
    Guid CategoryId,
    TransactionType Type,
    decimal Amount,
    string Currency,
    DateTimeOffset TransactionDateUtc,
    string Description,
    string PaymentMethod,
    string? Notes);

public sealed record TransactionQuery : PagedRequest
{
    public string? Search { get; init; }
    public TransactionType? Type { get; init; }
    public Guid? CategoryId { get; init; }
    public string? PaymentMethod { get; init; }
    public decimal? MinAmount { get; init; }
    public decimal? MaxAmount { get; init; }
    public DateTimeOffset? FromUtc { get; init; }
    public DateTimeOffset? ToUtc { get; init; }
    public string SortBy { get; init; } = "date";
    public string SortDirection { get; init; } = "desc";
}
