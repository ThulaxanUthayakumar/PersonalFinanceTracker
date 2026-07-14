namespace PersonalFinanceTracker.Domain.Services;

public static class FinanceMath
{
    public static decimal Balance(decimal income, decimal expenses) => income - expenses;

    public static decimal SavingsRate(decimal income, decimal expenses)
    {
        if (income <= 0)
        {
            return 0;
        }

        return Math.Round(((income - expenses) / income) * 100m, 2, MidpointRounding.AwayFromZero);
    }

    public static decimal ProgressPercent(decimal used, decimal limit)
    {
        if (limit <= 0)
        {
            return 0;
        }

        return Math.Round((used / limit) * 100m, 2, MidpointRounding.AwayFromZero);
    }
}
