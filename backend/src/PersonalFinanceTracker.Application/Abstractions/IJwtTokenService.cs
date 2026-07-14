namespace PersonalFinanceTracker.Application.Abstractions;

public interface IJwtTokenService
{
    Task<AccessTokenResult> CreateAccessTokenAsync(string userId, CancellationToken cancellationToken = default);
    RefreshTokenResult CreateRefreshToken();
    string HashRefreshToken(string token);
}

public sealed record AccessTokenResult(string Token, DateTimeOffset ExpiresAtUtc);
public sealed record RefreshTokenResult(string Token, string Hash, string FamilyId, DateTimeOffset ExpiresAtUtc);
