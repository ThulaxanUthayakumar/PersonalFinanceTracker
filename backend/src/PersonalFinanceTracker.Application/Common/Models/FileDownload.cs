namespace PersonalFinanceTracker.Application.Common.Models;

public sealed record FileDownload(byte[] Content, string ContentType, string FileName);
