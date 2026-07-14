using Microsoft.EntityFrameworkCore;
using PersonalFinanceTracker.Application.Abstractions;
using PersonalFinanceTracker.Application.Common.Exceptions;
using PersonalFinanceTracker.Application.DTOs;
using PersonalFinanceTracker.Domain.Entities;
using PersonalFinanceTracker.Domain.Enums;
using PersonalFinanceTracker.Domain.Services;

namespace PersonalFinanceTracker.Application.Services;

public sealed class SavingsGoalService(
    IRepository<SavingsGoal> goals,
    IRepository<SavingsContribution> contributions,
    IRepository<Notification> notifications,
    IRepository<UserPreference> preferences,
    IUnitOfWork unitOfWork) : ISavingsGoalService
{
    public async Task<IReadOnlyList<SavingsGoalDto>> GetAsync(string userId, CancellationToken cancellationToken = default)
    {
        var entities = await goals.Query().Include(x => x.Contributions)
            .Where(x => x.UserId == userId)
            .OrderBy(x => x.Status)
            .ThenBy(x => x.TargetDateUtc)
            .ToListAsync(cancellationToken);
        return entities.Select(Map).ToList();
    }

    public async Task<SavingsGoalDto> GetByIdAsync(string userId, Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await goals.Query().Include(x => x.Contributions)
            .FirstOrDefaultAsync(x => x.Id == id && x.UserId == userId, cancellationToken)
            ?? throw new NotFoundException("Savings goal not found.");
        return Map(entity);
    }

    public async Task<SavingsGoalDto> CreateAsync(string userId, UpsertSavingsGoalRequest request, CancellationToken cancellationToken = default)
    {
        await ValidateCurrencyAsync(userId, request.Currency, cancellationToken);
        var entity = new SavingsGoal
        {
            UserId = userId,
            Name = request.Name.Trim(),
            Description = request.Description?.Trim(),
            TargetAmount = decimal.Round(request.TargetAmount, 2),
            Currency = request.Currency.ToUpperInvariant(),
            TargetDateUtc = request.TargetDateUtc?.ToUniversalTime(),
            Icon = request.Icon?.Trim()
        };
        await goals.AddAsync(entity, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return await GetByIdAsync(userId, entity.Id, cancellationToken);
    }

    public async Task<SavingsGoalDto> UpdateAsync(string userId, Guid id, UpsertSavingsGoalRequest request, CancellationToken cancellationToken = default)
    {
        await ValidateCurrencyAsync(userId, request.Currency, cancellationToken);
        var entity = await goals.Query(false).FirstOrDefaultAsync(x => x.Id == id && x.UserId == userId, cancellationToken)
            ?? throw new NotFoundException("Savings goal not found.");
        entity.Name = request.Name.Trim();
        entity.Description = request.Description?.Trim();
        entity.TargetAmount = decimal.Round(request.TargetAmount, 2);
        entity.Currency = request.Currency.ToUpperInvariant();
        entity.TargetDateUtc = request.TargetDateUtc?.ToUniversalTime();
        entity.Icon = request.Icon?.Trim();
        goals.Update(entity);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return await GetByIdAsync(userId, id, cancellationToken);
    }

    public async Task DeleteAsync(string userId, Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await goals.Query(false).FirstOrDefaultAsync(x => x.Id == id && x.UserId == userId, cancellationToken)
            ?? throw new NotFoundException("Savings goal not found.");
        goals.Remove(entity);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task<SavingsGoalDto> AddContributionAsync(string userId, Guid id, AddContributionRequest request, CancellationToken cancellationToken = default)
    {
        var goal = await goals.Query(false).Include(x => x.Contributions)
            .FirstOrDefaultAsync(x => x.Id == id && x.UserId == userId, cancellationToken)
            ?? throw new NotFoundException("Savings goal not found.");
        var wasCompleted = goal.Status == GoalStatus.Completed;
        await contributions.AddAsync(new SavingsContribution
        {
            SavingsGoalId = id,
            UserId = userId,
            Amount = decimal.Round(request.Amount, 2),
            ContributionDateUtc = request.ContributionDateUtc.ToUniversalTime(),
            Notes = request.Notes?.Trim()
        }, cancellationToken);
        var newTotal = goal.Contributions.Sum(x => x.Amount) + request.Amount;
        if (newTotal >= goal.TargetAmount)
        {
            goal.Status = GoalStatus.Completed;
            goals.Update(goal);
            if (!wasCompleted)
            {
                await notifications.AddAsync(new Notification
                {
                    UserId = userId,
                    Type = NotificationType.GoalAchieved,
                    Title = "Savings goal achieved",
                    Message = $"Congratulations! You reached your {goal.Name} goal.",
                    ActionUrl = "/goals",
                    RelatedEntityType = nameof(SavingsGoal),
                    RelatedEntityId = goal.Id
                }, cancellationToken);
            }
        }
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return await GetByIdAsync(userId, id, cancellationToken);
    }

    public async Task DeleteContributionAsync(string userId, Guid goalId, Guid contributionId, CancellationToken cancellationToken = default)
    {
        var contribution = await contributions.Query(false).FirstOrDefaultAsync(x => x.Id == contributionId && x.SavingsGoalId == goalId && x.UserId == userId, cancellationToken)
            ?? throw new NotFoundException("Contribution not found.");
        contributions.Remove(contribution);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        var goal = await goals.Query(false).Include(x => x.Contributions).FirstAsync(x => x.Id == goalId && x.UserId == userId, cancellationToken);
        if (goal.Contributions.Where(x => x.Id != contributionId).Sum(x => x.Amount) < goal.TargetAmount && goal.Status == GoalStatus.Completed)
        {
            goal.Status = GoalStatus.Active;
            goals.Update(goal);
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
    }


    private async Task ValidateCurrencyAsync(string userId, string currency, CancellationToken cancellationToken)
    {
        var expected = await preferences.Query().Where(x => x.UserId == userId).Select(x => x.Currency).FirstOrDefaultAsync(cancellationToken) ?? "USD";
        if (!string.Equals(expected, currency, StringComparison.OrdinalIgnoreCase))
        {
            throw new AppException($"Savings goals must use the account currency {expected}.");
        }
    }

    private static SavingsGoalDto Map(SavingsGoal x)
    {
        var saved = x.Contributions.Sum(c => c.Amount);
        return new SavingsGoalDto(x.Id, x.Name, x.Description, x.TargetAmount, saved,
            Math.Max(0, x.TargetAmount - saved), FinanceMath.ProgressPercent(saved, x.TargetAmount),
            x.Currency, x.TargetDateUtc, x.Status, x.Icon,
            x.Contributions.OrderByDescending(c => c.ContributionDateUtc)
                .Select(c => new SavingsContributionDto(c.Id, c.Amount, c.ContributionDateUtc, c.Notes, c.CreatedAtUtc)).ToList());
    }
}
