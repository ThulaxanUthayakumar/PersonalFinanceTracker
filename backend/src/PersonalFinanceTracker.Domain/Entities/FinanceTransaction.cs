using PersonalFinanceTracker.Domain.Common;
using PersonalFinanceTracker.Domain.Enums;

namespace PersonalFinanceTracker.Domain.Entities;

public sealed class FinanceTransaction : AuditableEntity
{
    public required string UserId { get; set; }
    public Guid CategoryId { get; set; }
    public Category? Category { get; set; }
    public TransactionType Type { get; set; }
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "USD";
    public DateTimeOffset TransactionDateUtc { get; set; }
    public required string Description { get; set; }
    public string PaymentMethod { get; set; } = "Other";
    public string? Notes { get; set; }
    public string? ReceiptPath { get; set; }
    public string? ReceiptOriginalName { get; set; }
    public string? ReceiptContentType { get; set; }
    public bool IsDeleted { get; set; }
    public DateTimeOffset? DeletedAtUtc { get; set; }
}
