using System.ComponentModel.DataAnnotations;

namespace PersonalFinanceTracker.Api.Models;

public sealed record RegisterRequest(
    [Required, EmailAddress] string Email,
    [Required, MinLength(2), MaxLength(150)] string DisplayName,
    [Required, MinLength(8)] string Password);

public sealed record LoginRequest([Required, EmailAddress] string Email, [Required] string Password);
public sealed record ForgotPasswordRequest([Required, EmailAddress] string Email);
public sealed record ResetPasswordRequest([Required, EmailAddress] string Email, [Required] string Token, [Required, MinLength(8)] string NewPassword);
public sealed record VerifyEmailRequest([Required] string UserId, [Required] string Token);
public sealed record ChangePasswordRequest([Required] string CurrentPassword, [Required, MinLength(8)] string NewPassword);
public sealed record UpdateProfileRequest([Required, MinLength(2), MaxLength(150)] string DisplayName);
public sealed record UpdatePreferencesRequest(string Currency, string Language, string Theme, bool BudgetAlertsEnabled, bool GoalAlertsEnabled, bool MonthlyReminderEnabled);
public sealed record UserSummary(string Id, string Email, string DisplayName, string? ProfileImageUrl, IReadOnlyList<string> Roles, bool EmailConfirmed, bool IsActive);
public sealed record AuthResponse(string AccessToken, DateTimeOffset ExpiresAtUtc, UserSummary User);
