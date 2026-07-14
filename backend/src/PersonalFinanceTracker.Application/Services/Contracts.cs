using PersonalFinanceTracker.Application.Common.Models;
using PersonalFinanceTracker.Application.DTOs;

namespace PersonalFinanceTracker.Application.Services;

public interface ICategoryService
{
    Task<IReadOnlyList<CategoryDto>> GetAsync(string userId, CancellationToken cancellationToken = default);
    Task<CategoryDto> CreateAsync(string userId, UpsertCategoryRequest request, CancellationToken cancellationToken = default);
    Task<CategoryDto> UpdateAsync(string userId, Guid id, UpsertCategoryRequest request, CancellationToken cancellationToken = default);
    Task DeleteAsync(string userId, Guid id, CancellationToken cancellationToken = default);
}

public interface ITransactionService
{
    Task<PagedResult<TransactionDto>> GetAsync(string userId, TransactionQuery query, CancellationToken cancellationToken = default);
    Task<TransactionDto> GetByIdAsync(string userId, Guid id, CancellationToken cancellationToken = default);
    Task<TransactionDto> CreateAsync(string userId, UpsertTransactionRequest request, CancellationToken cancellationToken = default);
    Task<TransactionDto> UpdateAsync(string userId, Guid id, UpsertTransactionRequest request, CancellationToken cancellationToken = default);
    Task DeleteAsync(string userId, Guid id, CancellationToken cancellationToken = default);
    Task<TransactionDto> AttachReceiptAsync(string userId, Guid id, StoredFileResult file, CancellationToken cancellationToken = default);
    Task<FileDownload> ExportCsvAsync(string userId, TransactionQuery query, CancellationToken cancellationToken = default);
    Task<FileDownload> ExportExcelAsync(string userId, TransactionQuery query, CancellationToken cancellationToken = default);
}

public interface IBudgetService
{
    Task<IReadOnlyList<BudgetDto>> GetAsync(string userId, CancellationToken cancellationToken = default);
    Task<BudgetDto> GetByIdAsync(string userId, Guid id, CancellationToken cancellationToken = default);
    Task<BudgetDto> CreateAsync(string userId, UpsertBudgetRequest request, CancellationToken cancellationToken = default);
    Task<BudgetDto> UpdateAsync(string userId, Guid id, UpsertBudgetRequest request, CancellationToken cancellationToken = default);
    Task DeleteAsync(string userId, Guid id, CancellationToken cancellationToken = default);
}

public interface IBudgetAlertService
{
    Task EvaluateAsync(string userId, DateTimeOffset transactionDateUtc, CancellationToken cancellationToken = default);
}

public interface ISavingsGoalService
{
    Task<IReadOnlyList<SavingsGoalDto>> GetAsync(string userId, CancellationToken cancellationToken = default);
    Task<SavingsGoalDto> GetByIdAsync(string userId, Guid id, CancellationToken cancellationToken = default);
    Task<SavingsGoalDto> CreateAsync(string userId, UpsertSavingsGoalRequest request, CancellationToken cancellationToken = default);
    Task<SavingsGoalDto> UpdateAsync(string userId, Guid id, UpsertSavingsGoalRequest request, CancellationToken cancellationToken = default);
    Task DeleteAsync(string userId, Guid id, CancellationToken cancellationToken = default);
    Task<SavingsGoalDto> AddContributionAsync(string userId, Guid id, AddContributionRequest request, CancellationToken cancellationToken = default);
    Task DeleteContributionAsync(string userId, Guid goalId, Guid contributionId, CancellationToken cancellationToken = default);
}

public interface IDashboardService
{
    Task<DashboardDto> GetAsync(string userId, DateTimeOffset? monthUtc = null, CancellationToken cancellationToken = default);
}

public interface IReportService
{
    Task<ReportDto> GetAsync(string userId, DateTimeOffset fromUtc, DateTimeOffset toUtc, CancellationToken cancellationToken = default);
}

public interface INotificationService
{
    Task<PagedResult<NotificationDto>> GetAsync(string userId, int page, int pageSize, CancellationToken cancellationToken = default);
    Task<int> GetUnreadCountAsync(string userId, CancellationToken cancellationToken = default);
    Task MarkReadAsync(string userId, Guid id, CancellationToken cancellationToken = default);
    Task MarkAllReadAsync(string userId, CancellationToken cancellationToken = default);
    Task DeleteAsync(string userId, Guid id, CancellationToken cancellationToken = default);
}
