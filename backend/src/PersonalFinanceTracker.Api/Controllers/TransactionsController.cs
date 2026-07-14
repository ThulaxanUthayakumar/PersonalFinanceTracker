using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PersonalFinanceTracker.Application.Abstractions;
using PersonalFinanceTracker.Application.Common.Models;
using PersonalFinanceTracker.Application.DTOs;
using PersonalFinanceTracker.Application.Services;

namespace PersonalFinanceTracker.Api.Controllers;

[Authorize]
[Route("api/v1/transactions")]
public sealed class TransactionsController(
    ICurrentUserService currentUser,
    ITransactionService service,
    IFileStorageService fileStorage) : ApiControllerBase(currentUser)
{
    private static readonly HashSet<string> AllowedTypes = new(StringComparer.OrdinalIgnoreCase) { "image/jpeg", "image/png", "application/pdf" };

    [HttpGet]
    public async Task<ActionResult<PagedResult<TransactionDto>>> Get([FromQuery] TransactionQuery query, CancellationToken cancellationToken)
        => Ok(await service.GetAsync(UserId, query, cancellationToken));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<TransactionDto>> GetById(Guid id, CancellationToken cancellationToken)
        => Ok(await service.GetByIdAsync(UserId, id, cancellationToken));

    [HttpPost]
    public async Task<ActionResult<TransactionDto>> Create(UpsertTransactionRequest request, CancellationToken cancellationToken)
    {
        var result = await service.CreateAsync(UserId, request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<TransactionDto>> Update(Guid id, UpsertTransactionRequest request, CancellationToken cancellationToken)
        => Ok(await service.UpdateAsync(UserId, id, request, cancellationToken));

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await service.DeleteAsync(UserId, id, cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/receipt")]
    [RequestSizeLimit(5 * 1024 * 1024)]
    public async Task<ActionResult<TransactionDto>> UploadReceipt(Guid id, IFormFile file, CancellationToken cancellationToken)
    {
        if (file.Length is <= 0 or > 5 * 1024 * 1024) return BadRequest(new { message = "Receipt must be between 1 byte and 5 MB." });
        if (!AllowedTypes.Contains(file.ContentType)) return BadRequest(new { message = "Only JPG, PNG, and PDF receipts are allowed." });
        if (!await HasValidSignatureAsync(file, cancellationToken)) return BadRequest(new { message = "The file content does not match its declared type." });
        await using var stream = file.OpenReadStream();
        var stored = await fileStorage.SaveAsync(stream, file.FileName, file.ContentType, $"receipts/{UserId}", cancellationToken);
        return Ok(await service.AttachReceiptAsync(UserId, id, stored, cancellationToken));
    }


    [HttpGet("{id:guid}/receipt")]
    public async Task<IActionResult> DownloadReceipt(Guid id, CancellationToken cancellationToken)
    {
        var transaction = await service.GetByIdAsync(UserId, id, cancellationToken);
        if (string.IsNullOrWhiteSpace(transaction.ReceiptPath)) return NotFound(new { message = "Receipt not found." });
        try
        {
            var stream = await fileStorage.OpenReadAsync(transaction.ReceiptPath, cancellationToken);
            return File(stream, transaction.ReceiptContentType ?? "application/octet-stream", transaction.ReceiptOriginalName ?? "receipt");
        }
        catch (FileNotFoundException)
        {
            return NotFound(new { message = "Receipt file not found." });
        }
    }

    [HttpGet("export/csv")]
    public async Task<IActionResult> ExportCsv([FromQuery] TransactionQuery query, CancellationToken cancellationToken)
    {
        var file = await service.ExportCsvAsync(UserId, query, cancellationToken);
        return File(file.Content, file.ContentType, file.FileName);
    }

    [HttpGet("export/excel")]
    public async Task<IActionResult> ExportExcel([FromQuery] TransactionQuery query, CancellationToken cancellationToken)
    {
        var file = await service.ExportExcelAsync(UserId, query, cancellationToken);
        return File(file.Content, file.ContentType, file.FileName);
    }

    private static async Task<bool> HasValidSignatureAsync(IFormFile file, CancellationToken cancellationToken)
    {
        var buffer = new byte[8];
        await using var stream = file.OpenReadStream();
        var count = await stream.ReadAsync(buffer.AsMemory(0, buffer.Length), cancellationToken);
        if (count < 4) return false;
        return file.ContentType.ToLowerInvariant() switch
        {
            "image/jpeg" => buffer[0] == 0xFF && buffer[1] == 0xD8 && buffer[2] == 0xFF,
            "image/png" => buffer.Take(8).SequenceEqual(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }),
            "application/pdf" => buffer[0] == 0x25 && buffer[1] == 0x50 && buffer[2] == 0x44 && buffer[3] == 0x46,
            _ => false
        };
    }
}
