using System.Globalization;
using System.Text;
using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
using PersonalFinanceTracker.Application.Abstractions;
using PersonalFinanceTracker.Application.Common.Exceptions;
using PersonalFinanceTracker.Application.Common.Models;
using PersonalFinanceTracker.Application.DTOs;
using PersonalFinanceTracker.Domain.Entities;

namespace PersonalFinanceTracker.Application.Services;

public sealed class TransactionService(
    IRepository<FinanceTransaction> transactions,
    IRepository<Category> categories,
    IRepository<UserPreference> preferences,
    IUnitOfWork unitOfWork,
    IBudgetAlertService budgetAlertService) : ITransactionService
{
    public async Task<PagedResult<TransactionDto>> GetAsync(string userId, TransactionQuery query, CancellationToken cancellationToken = default)
    {
        var filtered = ApplyFilters(transactions.Query().Include(x => x.Category), userId, query);
        var total = await filtered.CountAsync(cancellationToken);
        var sorted = ApplySort(filtered, query.SortBy, query.SortDirection);
        var entities = await sorted
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<TransactionDto>(entities.Select(Map).ToList(), query.Page, query.PageSize, total);
    }

    public async Task<TransactionDto> GetByIdAsync(string userId, Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await transactions.Query()
            .Include(x => x.Category)
            .FirstOrDefaultAsync(x => x.Id == id && x.UserId == userId, cancellationToken)
            ?? throw new NotFoundException("Transaction not found.");
        return Map(entity);
    }

    public async Task<TransactionDto> CreateAsync(string userId, UpsertTransactionRequest request, CancellationToken cancellationToken = default)
    {
        await ValidateCategoryAsync(userId, request, cancellationToken);
        await ValidateCurrencyAsync(userId, request.Currency, cancellationToken);
        var entity = new FinanceTransaction
        {
            UserId = userId,
            CategoryId = request.CategoryId,
            Type = request.Type,
            Amount = decimal.Round(request.Amount, 2, MidpointRounding.AwayFromZero),
            Currency = request.Currency.ToUpperInvariant(),
            TransactionDateUtc = request.TransactionDateUtc.ToUniversalTime(),
            Description = request.Description.Trim(),
            PaymentMethod = request.PaymentMethod.Trim(),
            Notes = request.Notes?.Trim()
        };
        await transactions.AddAsync(entity, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        await budgetAlertService.EvaluateAsync(userId, entity.TransactionDateUtc, cancellationToken);
        return await GetByIdAsync(userId, entity.Id, cancellationToken);
    }

    public async Task<TransactionDto> UpdateAsync(string userId, Guid id, UpsertTransactionRequest request, CancellationToken cancellationToken = default)
    {
        await ValidateCategoryAsync(userId, request, cancellationToken);
        await ValidateCurrencyAsync(userId, request.Currency, cancellationToken);
        var entity = await transactions.Query(false).FirstOrDefaultAsync(x => x.Id == id && x.UserId == userId, cancellationToken)
            ?? throw new NotFoundException("Transaction not found.");

        entity.CategoryId = request.CategoryId;
        entity.Type = request.Type;
        entity.Amount = decimal.Round(request.Amount, 2, MidpointRounding.AwayFromZero);
        entity.Currency = request.Currency.ToUpperInvariant();
        entity.TransactionDateUtc = request.TransactionDateUtc.ToUniversalTime();
        entity.Description = request.Description.Trim();
        entity.PaymentMethod = request.PaymentMethod.Trim();
        entity.Notes = request.Notes?.Trim();
        transactions.Update(entity);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        await budgetAlertService.EvaluateAsync(userId, entity.TransactionDateUtc, cancellationToken);
        return await GetByIdAsync(userId, id, cancellationToken);
    }

    public async Task DeleteAsync(string userId, Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await transactions.Query(false).FirstOrDefaultAsync(x => x.Id == id && x.UserId == userId, cancellationToken)
            ?? throw new NotFoundException("Transaction not found.");
        entity.IsDeleted = true;
        entity.DeletedAtUtc = DateTimeOffset.UtcNow;
        transactions.Update(entity);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        await budgetAlertService.EvaluateAsync(userId, entity.TransactionDateUtc, cancellationToken);
    }

    public async Task<TransactionDto> AttachReceiptAsync(string userId, Guid id, StoredFileResult file, CancellationToken cancellationToken = default)
    {
        var entity = await transactions.Query(false).FirstOrDefaultAsync(x => x.Id == id && x.UserId == userId, cancellationToken)
            ?? throw new NotFoundException("Transaction not found.");
        if (entity.Type != Domain.Enums.TransactionType.Expense)
        {
            throw new AppException("Receipts can only be attached to expenses.");
        }
        entity.ReceiptPath = file.RelativePath;
        entity.ReceiptOriginalName = file.OriginalFileName;
        entity.ReceiptContentType = file.ContentType;
        transactions.Update(entity);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return await GetByIdAsync(userId, id, cancellationToken);
    }

    public async Task<FileDownload> ExportCsvAsync(string userId, TransactionQuery query, CancellationToken cancellationToken = default)
    {
        var entities = await ApplySort(ApplyFilters(transactions.Query().Include(x => x.Category), userId, query), query.SortBy, query.SortDirection)
            .Take(50_000)
            .ToListAsync(cancellationToken);
        var builder = new StringBuilder();
        builder.AppendLine("Date,Type,Category,Description,Payment Method,Amount,Currency,Notes");
        foreach (var item in entities)
        {
            builder.AppendLine(string.Join(",", new[]
            {
                Csv(item.TransactionDateUtc.ToString("O", CultureInfo.InvariantCulture)),
                Csv(item.Type.ToString()),
                Csv(item.Category?.Name ?? string.Empty),
                Csv(item.Description),
                Csv(item.PaymentMethod),
                Csv(item.Amount.ToString("0.00", CultureInfo.InvariantCulture)),
                Csv(item.Currency),
                Csv(item.Notes ?? string.Empty)
            }));
        }
        return new FileDownload(Encoding.UTF8.GetBytes(builder.ToString()), "text/csv", $"transactions-{DateTimeOffset.UtcNow:yyyyMMddHHmmss}.csv");
    }

    public async Task<FileDownload> ExportExcelAsync(string userId, TransactionQuery query, CancellationToken cancellationToken = default)
    {
        var entities = await ApplySort(ApplyFilters(transactions.Query().Include(x => x.Category), userId, query), query.SortBy, query.SortDirection)
            .Take(50_000)
            .ToListAsync(cancellationToken);
        using var workbook = new XLWorkbook();
        var worksheet = workbook.Worksheets.Add("Transactions");
        var headers = new[] { "Date", "Type", "Category", "Description", "Payment Method", "Amount", "Currency", "Notes" };
        for (var i = 0; i < headers.Length; i++) worksheet.Cell(1, i + 1).Value = headers[i];
        for (var row = 0; row < entities.Count; row++)
        {
            var item = entities[row];
            worksheet.Cell(row + 2, 1).Value = item.TransactionDateUtc.UtcDateTime;
            worksheet.Cell(row + 2, 2).Value = item.Type.ToString();
            worksheet.Cell(row + 2, 3).Value = item.Category?.Name ?? string.Empty;
            worksheet.Cell(row + 2, 4).Value = item.Description;
            worksheet.Cell(row + 2, 5).Value = item.PaymentMethod;
            worksheet.Cell(row + 2, 6).Value = item.Amount;
            worksheet.Cell(row + 2, 7).Value = item.Currency;
            worksheet.Cell(row + 2, 8).Value = item.Notes ?? string.Empty;
        }
        worksheet.Range(1, 1, 1, headers.Length).Style.Font.Bold = true;
        worksheet.Columns().AdjustToContents();
        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return new FileDownload(stream.ToArray(), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"transactions-{DateTimeOffset.UtcNow:yyyyMMddHHmmss}.xlsx");
    }


    private async Task ValidateCurrencyAsync(string userId, string currency, CancellationToken cancellationToken)
    {
        var expected = await preferences.Query().Where(x => x.UserId == userId).Select(x => x.Currency).FirstOrDefaultAsync(cancellationToken) ?? "USD";
        if (!string.Equals(expected, currency, StringComparison.OrdinalIgnoreCase))
        {
            throw new AppException($"Transactions must use the account currency {expected}.");
        }
    }

    private async Task ValidateCategoryAsync(string userId, UpsertTransactionRequest request, CancellationToken cancellationToken)
    {
        var category = await categories.Query().FirstOrDefaultAsync(
            x => x.Id == request.CategoryId && x.IsActive && (x.IsSystem || x.UserId == userId), cancellationToken)
            ?? throw new AppException("The selected category is invalid.");
        if (category.Type != request.Type)
        {
            throw new AppException("The category type does not match the transaction type.");
        }
    }

    private static IQueryable<FinanceTransaction> ApplyFilters(IQueryable<FinanceTransaction> queryable, string userId, TransactionQuery query)
    {
        queryable = queryable.Where(x => x.UserId == userId && !x.IsDeleted);
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim();
            queryable = queryable.Where(x => x.Description.Contains(search) || (x.Notes != null && x.Notes.Contains(search)));
        }
        if (query.Type.HasValue) queryable = queryable.Where(x => x.Type == query.Type.Value);
        if (query.CategoryId.HasValue) queryable = queryable.Where(x => x.CategoryId == query.CategoryId.Value);
        if (!string.IsNullOrWhiteSpace(query.PaymentMethod)) queryable = queryable.Where(x => x.PaymentMethod == query.PaymentMethod);
        if (query.MinAmount.HasValue) queryable = queryable.Where(x => x.Amount >= query.MinAmount.Value);
        if (query.MaxAmount.HasValue) queryable = queryable.Where(x => x.Amount <= query.MaxAmount.Value);
        if (query.FromUtc.HasValue) queryable = queryable.Where(x => x.TransactionDateUtc >= query.FromUtc.Value);
        if (query.ToUtc.HasValue) queryable = queryable.Where(x => x.TransactionDateUtc <= query.ToUtc.Value);
        return queryable;
    }

    private static IQueryable<FinanceTransaction> ApplySort(IQueryable<FinanceTransaction> queryable, string sortBy, string direction)
    {
        var descending = !string.Equals(direction, "asc", StringComparison.OrdinalIgnoreCase);
        return sortBy.ToLowerInvariant() switch
        {
            "amount" => descending ? queryable.OrderByDescending(x => x.Amount) : queryable.OrderBy(x => x.Amount),
            "description" => descending ? queryable.OrderByDescending(x => x.Description) : queryable.OrderBy(x => x.Description),
            "category" => descending ? queryable.OrderByDescending(x => x.Category!.Name) : queryable.OrderBy(x => x.Category!.Name),
            _ => descending ? queryable.OrderByDescending(x => x.TransactionDateUtc) : queryable.OrderBy(x => x.TransactionDateUtc)
        };
    }

    private static TransactionDto Map(FinanceTransaction x) => new(
        x.Id, x.CategoryId, x.Category?.Name ?? "Unknown", x.Type, x.Amount, x.Currency,
        x.TransactionDateUtc, x.Description, x.PaymentMethod, x.Notes, x.ReceiptPath,
        x.ReceiptOriginalName, x.ReceiptContentType, x.CreatedAtUtc, x.UpdatedAtUtc);

    private static string Csv(string value) => $"\"{value.Replace("\"", "\"\"")}\"";
}
