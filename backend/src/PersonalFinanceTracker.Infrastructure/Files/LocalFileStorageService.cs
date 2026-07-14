using Microsoft.Extensions.Hosting;
using PersonalFinanceTracker.Application.Abstractions;

namespace PersonalFinanceTracker.Infrastructure.Files;

public sealed class LocalFileStorageService : IFileStorageService
{
    private readonly string _webRoot;
    private readonly string _privateRoot;

    public LocalFileStorageService(IHostEnvironment environment)
    {
        _webRoot = Path.Combine(environment.ContentRootPath, "wwwroot");
        _privateRoot = Path.Combine(environment.ContentRootPath, "storage");
        Directory.CreateDirectory(_webRoot);
        Directory.CreateDirectory(_privateRoot);
    }

    public async Task<StoredFileResult> SaveAsync(Stream content, string originalFileName, string contentType, string folder, CancellationToken cancellationToken = default)
    {
        var safeFolder = SanitizeFolder(folder);
        var extension = Path.GetExtension(originalFileName).ToLowerInvariant();
        var generated = $"{Guid.NewGuid():N}{extension}";
        var isPublic = safeFolder.StartsWith("profiles", StringComparison.OrdinalIgnoreCase);
        var storageRelative = Path.Combine(safeFolder, generated);
        var root = isPublic ? Path.Combine(_webRoot, "uploads") : _privateRoot;
        var absolute = SafeCombine(root, storageRelative);
        Directory.CreateDirectory(Path.GetDirectoryName(absolute)!);
        await using var output = File.Create(absolute);
        await content.CopyToAsync(output, cancellationToken);
        var returnedPath = isPublic
            ? "/uploads/" + storageRelative.Replace('\\', '/')
            : "private/" + storageRelative.Replace('\\', '/');
        return new StoredFileResult(returnedPath, Path.GetFileName(originalFileName), contentType, output.Length);
    }

    public Task<Stream> OpenReadAsync(string relativePath, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var (root, normalized) = Resolve(relativePath);
        var absolute = SafeCombine(root, normalized);
        if (!File.Exists(absolute)) throw new FileNotFoundException("Stored file not found.", absolute);
        Stream stream = new FileStream(absolute, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, FileOptions.Asynchronous | FileOptions.SequentialScan);
        return Task.FromResult(stream);
    }

    public Task DeleteAsync(string relativePath, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var (root, normalized) = Resolve(relativePath);
        var absolute = SafeCombine(root, normalized);
        if (File.Exists(absolute)) File.Delete(absolute);
        return Task.CompletedTask;
    }

    private (string Root, string Relative) Resolve(string path)
    {
        if (path.StartsWith("/uploads/", StringComparison.OrdinalIgnoreCase))
            return (Path.Combine(_webRoot, "uploads"), path[9..]);
        if (path.StartsWith("private/", StringComparison.OrdinalIgnoreCase))
            return (_privateRoot, path[8..]);
        throw new InvalidOperationException("Unsupported stored-file path.");
    }

    private static string SanitizeFolder(string folder)
    {
        var segments = folder.Replace('\\', '/').Split('/', StringSplitOptions.RemoveEmptyEntries)
            .Select(segment => string.Concat(segment.Where(ch => !Path.GetInvalidFileNameChars().Contains(ch))))
            .Where(segment => !string.IsNullOrWhiteSpace(segment) && segment is not "." and not "..");
        return Path.Combine(segments.ToArray());
    }

    private static string SafeCombine(string root, string relative)
    {
        var fullRoot = Path.GetFullPath(root) + Path.DirectorySeparatorChar;
        var fullPath = Path.GetFullPath(Path.Combine(root, relative));
        if (!fullPath.StartsWith(fullRoot, StringComparison.Ordinal)) throw new InvalidOperationException("Invalid file path.");
        return fullPath;
    }
}
