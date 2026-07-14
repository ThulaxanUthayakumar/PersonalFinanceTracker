using FluentAssertions;
using PersonalFinanceTracker.Domain.Services;

namespace PersonalFinanceTracker.Domain.Tests;

public sealed class FinanceMathTests
{
    [Fact]
    public void Balance_subtracts_expenses_from_income() => FinanceMath.Balance(5000m, 1250m).Should().Be(3750m);

    [Theory]
    [InlineData(5000, 4000, 20)]
    [InlineData(1000, 1000, 0)]
    [InlineData(0, 100, 0)]
    public void Savings_rate_is_deterministic(decimal income, decimal expenses, decimal expected)
        => FinanceMath.SavingsRate(income, expenses).Should().Be(expected);

    [Fact]
    public void Progress_allows_values_above_one_hundred_for_exceeded_budgets()
        => FinanceMath.ProgressPercent(125m, 100m).Should().Be(125m);
}
