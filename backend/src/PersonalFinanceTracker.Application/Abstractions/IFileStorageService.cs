namespace PersonalFinanceTracker.Application.Abstractions;

public interface IFileStorageService
{
    Task<StoredFileResult> SaveAsync(
        Stream content,
        string originalFileName,
        string contentType,
        string folder,
        CancellationToken cancellationToken = default);

    Task<Stream> OpenReadAsync(string relativePath, CancellationToken cancellationToken = default);
    Task DeleteAsync(string relativePath, CancellationToken cancellationToken = default);
}

public sealed record StoredFileResult(string RelativePath, string OriginalFileName, string ContentType, long SizeBytes);
