using FluentValidation;
using PersonalFinanceTracker.Application.DTOs;

namespace PersonalFinanceTracker.Application.Validation;

public sealed class UpsertCategoryRequestValidator : AbstractValidator<UpsertCategoryRequest>
{
    public UpsertCategoryRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Color).MaximumLength(30);
        RuleFor(x => x.Icon).MaximumLength(50);
    }
}

public sealed class UpsertTransactionRequestValidator : AbstractValidator<UpsertTransactionRequest>
{
    public UpsertTransactionRequestValidator()
    {
        RuleFor(x => x.CategoryId).NotEmpty();
        RuleFor(x => x.Amount).GreaterThan(0).LessThanOrEqualTo(999_999_999_999m);
        RuleFor(x => x.Currency).NotEmpty().Length(3).Matches("^[A-Za-z]{3}$");
        RuleFor(x => x.Description).NotEmpty().MaximumLength(300);
        RuleFor(x => x.PaymentMethod).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Notes).MaximumLength(2000);
        RuleFor(x => x.TransactionDateUtc).NotEmpty();
    }
}

public sealed class UpsertBudgetRequestValidator : AbstractValidator<UpsertBudgetRequest>
{
    public UpsertBudgetRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(150);
        RuleFor(x => x.LimitAmount).GreaterThan(0);
        RuleFor(x => x.Currency).NotEmpty().Length(3).Matches("^[A-Za-z]{3}$");
        RuleFor(x => x.EndDateUtc).GreaterThanOrEqualTo(x => x.StartDateUtc);
        RuleFor(x => x.AlertThresholds)
            .Must(values => values is null || values.All(value => value is >= 1 and <= 200))
            .WithMessage("Every alert threshold must be between 1 and 200.");
    }
}

public sealed class UpsertSavingsGoalRequestValidator : AbstractValidator<UpsertSavingsGoalRequest>
{
    public UpsertSavingsGoalRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(150);
        RuleFor(x => x.Description).MaximumLength(1000);
        RuleFor(x => x.TargetAmount).GreaterThan(0);
        RuleFor(x => x.Currency).NotEmpty().Length(3).Matches("^[A-Za-z]{3}$");
    }
}

public sealed class AddContributionRequestValidator : AbstractValidator<AddContributionRequest>
{
    public AddContributionRequestValidator()
    {
        RuleFor(x => x.Amount).GreaterThan(0);
        RuleFor(x => x.ContributionDateUtc).NotEmpty();
        RuleFor(x => x.Notes).MaximumLength(1000);
    }
}
