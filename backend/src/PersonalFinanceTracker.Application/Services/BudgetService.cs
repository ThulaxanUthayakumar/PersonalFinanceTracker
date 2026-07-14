using Microsoft.EntityFrameworkCore;
using PersonalFinanceTracker.Application.Abstractions;
using PersonalFinanceTracker.Application.Common.Exceptions;
using PersonalFinanceTracker.Application.DTOs;
using PersonalFinanceTracker.Domain.Entities;
using PersonalFinanceTracker.Domain.Enums;
using PersonalFinanceTracker.Domain.Services;

namespace PersonalFinanceTracker.Application.Services;

public sealed class BudgetService(
    IRepository<Budget> budgets,
    IRepository<Category> categories,
    IRepository<FinanceTransaction> transactions,
    IRepository<UserPreference> preferences,
    IUnitOfWork unitOfWork) : IBudgetService
{
    public async Task<IReadOnlyList<BudgetDto>> GetAsync(string userId, CancellationToken cancellationToken = default)
    {
        var entities = await budgets.Query().Include(x => x.Category)
            .Where(x => x.UserId == userId)
            .OrderByDescending(x => x.IsActive)
            .ThenByDescending(x => x.StartDateUtc)
            .ToListAsync(cancellationToken);
        return await MapManyAsync(userId, entities, cancellationToken);
    }

    public async Task<BudgetDto> GetByIdAsync(string userId, Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await budgets.Query().Include(x => x.Category)
            .FirstOrDefaultAsync(x => x.Id == id && x.UserId == userId, cancellationToken)
            ?? throw new NotFoundException("Budget not found.");
        return await MapAsync(userId, entity, cancellationToken);
    }

    public async Task<BudgetDto> CreateAsync(string userId, UpsertBudgetRequest request, CancellationToken cancellationToken = default)
    {
        await ValidateCategoryAsync(userId, request.CategoryId, cancellationToken);
        await ValidateCurrencyAsync(userId, request.Currency, cancellationToken);
        var entity = new Budget
        {
            UserId = userId,
            Name = request.Name.Trim(),
            CategoryId = request.CategoryId,
            PeriodType = request.PeriodType,
            StartDateUtc = request.StartDateUtc.ToUniversalTime(),
            EndDateUtc = request.EndDateUtc.ToUniversalTime(),
            LimitAmount = decimal.Round(request.LimitAmount, 2),
            Currency = request.Currency.ToUpperInvariant(),
            IsActive = request.IsActive,
            AlertThresholdsCsv = NormalizeThresholds(request.AlertThresholds)
        };
        await budgets.AddAsync(entity, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return await GetByIdAsync(userId, entity.Id, cancellationToken);
    }

    public async Task<BudgetDto> UpdateAsync(string userId, Guid id, UpsertBudgetRequest request, CancellationToken cancellationToken = default)
    {
        await ValidateCategoryAsync(userId, request.CategoryId, cancellationToken);
        await ValidateCurrencyAsync(userId, request.Currency, cancellationToken);
        var entity = await budgets.Query(false).FirstOrDefaultAsync(x => x.Id == id && x.UserId == userId, cancellationToken)
            ?? throw new NotFoundException("Budget not found.");
        entity.Name = request.Name.Trim();
        entity.CategoryId = request.CategoryId;
        entity.PeriodType = request.PeriodType;
        entity.StartDateUtc = request.StartDateUtc.ToUniversalTime();
        entity.EndDateUtc = request.EndDateUtc.ToUniversalTime();
        entity.LimitAmount = decimal.Round(request.LimitAmount, 2);
        entity.Currency = request.Currency.ToUpperInvariant();
        entity.IsActive = request.IsActive;
        entity.AlertThresholdsCsv = NormalizeThresholds(request.AlertThresholds);
        budgets.Update(entity);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return await GetByIdAsync(userId, id, cancellationToken);
    }

    public async Task DeleteAsync(string userId, Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await budgets.Query(false).FirstOrDefaultAsync(x => x.Id == id && x.UserId == userId, cancellationToken)
            ?? throw new NotFoundException("Budget not found.");
        budgets.Remove(entity);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private async Task<IReadOnlyList<BudgetDto>> MapManyAsync(string userId, IReadOnlyList<Budget> entities, CancellationToken cancellationToken)
    {
        var output = new List<BudgetDto>(entities.Count);
        foreach (var entity in entities) output.Add(await MapAsync(userId, entity, cancellationToken));
        return output;
    }

    private async Task<BudgetDto> MapAsync(string userId, Budget entity, CancellationToken cancellationToken)
    {
        var used = await transactions.Query()
            .Where(x => x.UserId == userId && !x.IsDeleted && x.Type == TransactionType.Expense
                && x.TransactionDateUtc >= entity.StartDateUtc && x.TransactionDateUtc <= entity.EndDateUtc
                && (!entity.CategoryId.HasValue || x.CategoryId == entity.CategoryId.Value))
            .SumAsync(x => (decimal?)x.Amount, cancellationToken) ?? 0m;
        var progress = FinanceMath.ProgressPercent(used, entity.LimitAmount);
        return new BudgetDto(entity.Id, entity.Name, entity.CategoryId, entity.Category?.Name, entity.PeriodType,
            entity.StartDateUtc, entity.EndDateUtc, entity.LimitAmount, used, entity.LimitAmount - used,
            progress, entity.Currency, entity.IsActive, ParseThresholds(entity.AlertThresholdsCsv));
    }


    private async Task ValidateCurrencyAsync(string userId, string currency, CancellationToken cancellationToken)
    {
        var expected = await preferences.Query().Where(x => x.UserId == userId).Select(x => x.Currency).FirstOrDefaultAsync(cancellationToken) ?? "USD";
        if (!string.Equals(expected, currency, StringComparison.OrdinalIgnoreCase))
        {
            throw new AppException($"Budgets must use the account currency {expected}.");
        }
    }

    private async Task ValidateCategoryAsync(string userId, Guid? categoryId, CancellationToken cancellationToken)
    {
        if (!categoryId.HasValue) return;
        var valid = await categories.AnyAsync(x => x.Id == categoryId.Value && x.IsActive && x.Type == TransactionType.Expense && (x.IsSystem || x.UserId == userId), cancellationToken);
        if (!valid) throw new AppException("The selected expense category is invalid.");
    }

    private static string NormalizeThresholds(IReadOnlyList<int>? values)
        => string.Join(",", (values is { Count: > 0 } ? values : new[] { 50, 75, 90, 100 }).Distinct().OrderBy(x => x));

    internal static IReadOnlyList<int> ParseThresholds(string csv)
        => csv.Split(',', StringSplitOptions.RemoveEmptyEntries).Select(x => int.TryParse(x, out var value) ? value : 0).Where(x => x > 0).Distinct().OrderBy(x => x).ToList();
}

public sealed class BudgetAlertService(
    IRepository<Budget> budgets,
    IRepository<BudgetAlertRecord> alertRecords,
    IRepository<FinanceTransaction> transactions,
    IRepository<Notification> notifications,
    IUnitOfWork unitOfWork) : IBudgetAlertService
{
    public async Task EvaluateAsync(string userId, DateTimeOffset transactionDateUtc, CancellationToken cancellationToken = default)
    {
        var applicable = await budgets.Query()
            .Where(x => x.UserId == userId && x.IsActive && transactionDateUtc >= x.StartDateUtc && transactionDateUtc <= x.EndDateUtc)
            .ToListAsync(cancellationToken);
        foreach (var budget in applicable)
        {
            var used = await transactions.Query()
                .Where(x => x.UserId == userId && !x.IsDeleted && x.Type == TransactionType.Expense
                    && x.TransactionDateUtc >= budget.StartDateUtc && x.TransactionDateUtc <= budget.EndDateUtc
                    && (!budget.CategoryId.HasValue || x.CategoryId == budget.CategoryId.Value))
                .SumAsync(x => (decimal?)x.Amount, cancellationToken) ?? 0m;
            var progress = FinanceMath.ProgressPercent(used, budget.LimitAmount);
            foreach (var threshold in BudgetService.ParseThresholds(budget.AlertThresholdsCsv).Where(x => progress >= x))
            {
                var exists = await alertRecords.AnyAsync(x => x.BudgetId == budget.Id && x.UserId == userId && x.ThresholdPercent == threshold
                    && x.PeriodStartUtc == budget.StartDateUtc && x.PeriodEndUtc == budget.EndDateUtc, cancellationToken);
                if (exists) continue;
                await alertRecords.AddAsync(new BudgetAlertRecord
                {
                    BudgetId = budget.Id,
                    UserId = userId,
                    ThresholdPercent = threshold,
                    PeriodStartUtc = budget.StartDateUtc,
                    PeriodEndUtc = budget.EndDateUtc
                }, cancellationToken);
                await notifications.AddAsync(new Notification
                {
                    UserId = userId,
                    Type = progress > 100 ? NotificationType.BudgetExceeded : NotificationType.BudgetThreshold,
                    Title = progress > 100 ? "Budget exceeded" : $"Budget reached {threshold}%",
                    Message = $"{budget.Name} is at {progress:0.##}% ({used:0.00} of {budget.LimitAmount:0.00} {budget.Currency}).",
                    ActionUrl = "/budgets",
                    RelatedEntityType = nameof(Budget),
                    RelatedEntityId = budget.Id
                }, cancellationToken);
            }
        }
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
