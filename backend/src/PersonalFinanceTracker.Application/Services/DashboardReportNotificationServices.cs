using Microsoft.EntityFrameworkCore;
using PersonalFinanceTracker.Application.Abstractions;
using PersonalFinanceTracker.Application.Common.Exceptions;
using PersonalFinanceTracker.Application.Common.Models;
using PersonalFinanceTracker.Application.DTOs;
using PersonalFinanceTracker.Domain.Entities;
using PersonalFinanceTracker.Domain.Enums;
using PersonalFinanceTracker.Domain.Services;

namespace PersonalFinanceTracker.Application.Services;

public sealed class DashboardService(
    IRepository<FinanceTransaction> transactions,
    IRepository<Notification> notifications,
    IBudgetService budgetService,
    ISavingsGoalService goalService) : IDashboardService
{
    public async Task<DashboardDto> GetAsync(string userId, DateTimeOffset? monthUtc = null, CancellationToken cancellationToken = default)
    {
        var selected = monthUtc?.ToUniversalTime() ?? DateTimeOffset.UtcNow;
        var monthStart = new DateTimeOffset(selected.Year, selected.Month, 1, 0, 0, 0, TimeSpan.Zero);
        var monthEnd = monthStart.AddMonths(1).AddTicks(-1);
        var query = transactions.Query().Include(x => x.Category).Where(x => x.UserId == userId && !x.IsDeleted);
        var totalIncome = await query.Where(x => x.Type == TransactionType.Income).SumAsync(x => (decimal?)x.Amount, cancellationToken) ?? 0;
        var totalExpenses = await query.Where(x => x.Type == TransactionType.Expense).SumAsync(x => (decimal?)x.Amount, cancellationToken) ?? 0;
        var monthlyIncome = await query.Where(x => x.Type == TransactionType.Income && x.TransactionDateUtc >= monthStart && x.TransactionDateUtc <= monthEnd).SumAsync(x => (decimal?)x.Amount, cancellationToken) ?? 0;
        var monthlyExpenses = await query.Where(x => x.Type == TransactionType.Expense && x.TransactionDateUtc >= monthStart && x.TransactionDateUtc <= monthEnd).SumAsync(x => (decimal?)x.Amount, cancellationToken) ?? 0;
        var topCategories = await query.Where(x => x.Type == TransactionType.Expense && x.TransactionDateUtc >= monthStart && x.TransactionDateUtc <= monthEnd)
            .GroupBy(x => new { x.CategoryId, CategoryName = x.Category!.Name })
            .Select(x => new CategoryAmount(x.Key.CategoryId, x.Key.CategoryName, x.Sum(t => t.Amount)))
            .OrderByDescending(x => x.Amount).Take(6).ToListAsync(cancellationToken);
        var recent = await query.OrderByDescending(x => x.TransactionDateUtc).Take(8).ToListAsync(cancellationToken);
        var firstTrendMonth = monthStart.AddMonths(-5);
        var trendRows = await query.Where(x => x.TransactionDateUtc >= firstTrendMonth && x.TransactionDateUtc <= monthEnd)
            .GroupBy(x => new { x.TransactionDateUtc.Year, x.TransactionDateUtc.Month, x.Type })
            .Select(x => new { x.Key.Year, x.Key.Month, x.Key.Type, Amount = x.Sum(t => t.Amount) })
            .ToListAsync(cancellationToken);
        var trend = Enumerable.Range(0, 6).Select(i => firstTrendMonth.AddMonths(i)).Select(m =>
        {
            var income = trendRows.Where(x => x.Year == m.Year && x.Month == m.Month && x.Type == TransactionType.Income).Sum(x => x.Amount);
            var expenses = trendRows.Where(x => x.Year == m.Year && x.Month == m.Month && x.Type == TransactionType.Expense).Sum(x => x.Amount);
            return new MetricPoint(m.ToString("MMM yyyy"), income, expenses, income - expenses);
        }).ToList();
        var unread = await notifications.Query().CountAsync(x => x.UserId == userId && !x.IsRead, cancellationToken);
        return new DashboardDto(totalIncome, totalExpenses, totalIncome - totalExpenses, FinanceMath.Balance(totalIncome, totalExpenses),
            monthlyIncome, monthlyExpenses, FinanceMath.SavingsRate(monthlyIncome, monthlyExpenses), unread,
            topCategories, await budgetService.GetAsync(userId, cancellationToken), await goalService.GetAsync(userId, cancellationToken),
            recent.Select(x => new TransactionDto(x.Id, x.CategoryId, x.Category?.Name ?? "Unknown", x.Type, x.Amount, x.Currency,
                x.TransactionDateUtc, x.Description, x.PaymentMethod, x.Notes, x.ReceiptPath, x.ReceiptOriginalName, x.ReceiptContentType, x.CreatedAtUtc, x.UpdatedAtUtc)).ToList(), trend);
    }
}

public sealed class ReportService(IRepository<FinanceTransaction> transactions) : IReportService
{
    public async Task<ReportDto> GetAsync(string userId, DateTimeOffset fromUtc, DateTimeOffset toUtc, CancellationToken cancellationToken = default)
    {
        fromUtc = fromUtc.ToUniversalTime();
        toUtc = toUtc.ToUniversalTime();
        if (toUtc < fromUtc) throw new AppException("The report end date must be on or after the start date.");
        if ((toUtc - fromUtc).TotalDays > 3660) throw new AppException("The maximum report range is 10 years.");
        var query = transactions.Query().Include(x => x.Category)
            .Where(x => x.UserId == userId && !x.IsDeleted && x.TransactionDateUtc >= fromUtc && x.TransactionDateUtc <= toUtc);
        var income = await query.Where(x => x.Type == TransactionType.Income).SumAsync(x => (decimal?)x.Amount, cancellationToken) ?? 0;
        var expenses = await query.Where(x => x.Type == TransactionType.Expense).SumAsync(x => (decimal?)x.Amount, cancellationToken) ?? 0;
        var rows = await query.GroupBy(x => new { Day = x.TransactionDateUtc.Date, x.Type })
            .Select(x => new { x.Key.Day, x.Key.Type, Amount = x.Sum(t => t.Amount) }).ToListAsync(cancellationToken);
        var trend = rows.GroupBy(x => x.Day).OrderBy(x => x.Key).Select(group =>
        {
            var dayIncome = group.Where(x => x.Type == TransactionType.Income).Sum(x => x.Amount);
            var dayExpenses = group.Where(x => x.Type == TransactionType.Expense).Sum(x => x.Amount);
            return new MetricPoint(group.Key.ToString("yyyy-MM-dd"), dayIncome, dayExpenses, dayIncome - dayExpenses);
        }).ToList();
        var category = await query.Where(x => x.Type == TransactionType.Expense)
            .GroupBy(x => new { x.CategoryId, Name = x.Category!.Name })
            .Select(x => new CategoryAmount(x.Key.CategoryId, x.Key.Name, x.Sum(t => t.Amount)))
            .OrderByDescending(x => x.Amount).ToListAsync(cancellationToken);
        var largest = await query.OrderByDescending(x => x.Amount).Take(10).ToListAsync(cancellationToken);
        var days = Math.Max(1, (int)Math.Ceiling((toUtc - fromUtc).TotalDays) + 1);
        return new ReportDto(fromUtc, toUtc, income, expenses, income - expenses, FinanceMath.SavingsRate(income, expenses),
            Math.Round(expenses / days, 2), trend, category,
            largest.Select(x => new TransactionDto(x.Id, x.CategoryId, x.Category?.Name ?? "Unknown", x.Type, x.Amount,
                x.Currency, x.TransactionDateUtc, x.Description, x.PaymentMethod, x.Notes, x.ReceiptPath,
                x.ReceiptOriginalName, x.ReceiptContentType, x.CreatedAtUtc, x.UpdatedAtUtc)).ToList());
    }
}

public sealed class NotificationService(IRepository<Notification> notifications, IUnitOfWork unitOfWork) : INotificationService
{
    public async Task<PagedResult<NotificationDto>> GetAsync(string userId, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);
        var query = notifications.Query().Where(x => x.UserId == userId).OrderByDescending(x => x.CreatedAtUtc);
        var count = await query.CountAsync(cancellationToken);
        var items = await query.Skip((page - 1) * pageSize).Take(pageSize)
            .Select(x => new NotificationDto(x.Id, x.Type, x.Title, x.Message, x.IsRead, x.ActionUrl, x.CreatedAtUtc))
            .ToListAsync(cancellationToken);
        return new PagedResult<NotificationDto>(items, page, pageSize, count);
    }

    public Task<int> GetUnreadCountAsync(string userId, CancellationToken cancellationToken = default)
        => notifications.Query().CountAsync(x => x.UserId == userId && !x.IsRead, cancellationToken);

    public async Task MarkReadAsync(string userId, Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await notifications.Query(false).FirstOrDefaultAsync(x => x.Id == id && x.UserId == userId, cancellationToken)
            ?? throw new NotFoundException("Notification not found.");
        entity.IsRead = true;
        notifications.Update(entity);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task MarkAllReadAsync(string userId, CancellationToken cancellationToken = default)
    {
        var items = await notifications.Query(false).Where(x => x.UserId == userId && !x.IsRead).ToListAsync(cancellationToken);
        foreach (var item in items) { item.IsRead = true; notifications.Update(item); }
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(string userId, Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await notifications.Query(false).FirstOrDefaultAsync(x => x.Id == id && x.UserId == userId, cancellationToken)
            ?? throw new NotFoundException("Notification not found.");
        notifications.Remove(entity);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
