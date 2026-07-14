using FluentAssertions;
using PersonalFinanceTracker.Application.DTOs;
using PersonalFinanceTracker.Application.Validation;
using PersonalFinanceTracker.Domain.Enums;

namespace PersonalFinanceTracker.Application.Tests;

public sealed class ValidatorTests
{
    [Fact]
    public async Task Transaction_validator_rejects_non_positive_amount()
    {
        var validator = new UpsertTransactionRequestValidator();
        var result = await validator.ValidateAsync(new UpsertTransactionRequest(Guid.NewGuid(), TransactionType.Expense, 0, "USD", DateTimeOffset.UtcNow, "Lunch", "Card", null));
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(x => x.PropertyName == "Amount");
    }

    [Fact]
    public async Task Budget_validator_rejects_inverted_dates()
    {
        var validator = new UpsertBudgetRequestValidator();
        var result = await validator.ValidateAsync(new UpsertBudgetRequest("Food", null, BudgetPeriodType.Custom, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow.AddDays(-1), 100, "USD", true, [50, 90]));
        result.IsValid.Should().BeFalse();
    }
}
