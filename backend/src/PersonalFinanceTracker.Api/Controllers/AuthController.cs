using System.Net;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using PersonalFinanceTracker.Api.Models;
using PersonalFinanceTracker.Application.Abstractions;
using PersonalFinanceTracker.Domain.Entities;
using PersonalFinanceTracker.Persistence.Identity;
using PersonalFinanceTracker.Persistence.Persistence;

namespace PersonalFinanceTracker.Api.Controllers;

[ApiController]
[Route("api/v1/auth")]
[EnableRateLimiting("auth")]
public sealed class AuthController(
    UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager,
    IJwtTokenService tokenService,
    IEmailSender emailSender,
    ApplicationDbContext dbContext,
    IConfiguration configuration) : ControllerBase
{
    private const string RefreshCookie = "pft_refresh";

    [HttpPost("register")]
    [AllowAnonymous]
    public async Task<IActionResult> Register(RegisterRequest request, CancellationToken cancellationToken)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        if (await userManager.FindByEmailAsync(email) is not null)
        {
            return Conflict(new ProblemDetails { Status = 409, Title = "Account already exists", Detail = "An account with this email already exists." });
        }
        var user = new ApplicationUser { UserName = email, Email = email, DisplayName = request.DisplayName.Trim(), IsActive = true };
        var result = await userManager.CreateAsync(user, request.Password);
        if (!result.Succeeded) return BadRequest(ToValidationProblem(result));
        await userManager.AddToRoleAsync(user, "User");
        dbContext.UserPreferences.Add(new UserPreference { UserId = user.Id });
        await dbContext.SaveChangesAsync(cancellationToken);
        var token = await userManager.GenerateEmailConfirmationTokenAsync(user);
        var url = $"{configuration["Client:BaseUrl"]}/verify-email?userId={Uri.EscapeDataString(user.Id)}&token={Uri.EscapeDataString(token)}";
        await emailSender.SendAsync(email, "Verify your Personal Finance Tracker account", $"<p>Verify your account by opening <a href=\"{WebUtility.HtmlEncode(url)}\">this link</a>.</p>", cancellationToken);
        return Accepted(new { message = "Registration succeeded. Check your email to verify the account." });
    }

    [HttpPost("verify-email")]
    [AllowAnonymous]
    public async Task<IActionResult> VerifyEmail(VerifyEmailRequest request)
    {
        var user = await userManager.FindByIdAsync(request.UserId);
        if (user is null) return BadRequest(new { message = "The verification link is invalid." });
        var result = await userManager.ConfirmEmailAsync(user, request.Token);
        return result.Succeeded ? Ok(new { message = "Email verified." }) : BadRequest(ToValidationProblem(result));
    }

    [HttpPost("resend-verification")]
    [AllowAnonymous]
    public async Task<IActionResult> Resend(ForgotPasswordRequest request, CancellationToken cancellationToken)
    {
        var user = await userManager.FindByEmailAsync(request.Email.Trim());
        if (user is not null && !user.EmailConfirmed)
        {
            var token = await userManager.GenerateEmailConfirmationTokenAsync(user);
            var url = $"{configuration["Client:BaseUrl"]}/verify-email?userId={Uri.EscapeDataString(user.Id)}&token={Uri.EscapeDataString(token)}";
            await emailSender.SendAsync(user.Email!, "Verify your account", $"<p>Verify your account by opening <a href=\"{WebUtility.HtmlEncode(url)}\">this link</a>.</p>", cancellationToken);
        }
        return Accepted(new { message = "If the account requires verification, a new email has been sent." });
    }

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<ActionResult<AuthResponse>> Login(LoginRequest request, CancellationToken cancellationToken)
    {
        var user = await userManager.FindByEmailAsync(request.Email.Trim());
        if (user is null || !user.IsActive) return Unauthorized(new { message = "Invalid email or password." });
        var result = await signInManager.CheckPasswordSignInAsync(user, request.Password, lockoutOnFailure: true);
        if (result.IsLockedOut) return StatusCode(423, new { message = "The account is temporarily locked." });
        if (result.IsNotAllowed) return StatusCode(403, new { message = "Verify your email before signing in." });
        if (!result.Succeeded) return Unauthorized(new { message = "Invalid email or password." });
        return await IssueSessionAsync(user, null, cancellationToken);
    }

    [HttpPost("refresh")]
    [AllowAnonymous]
    public async Task<ActionResult<AuthResponse>> Refresh(CancellationToken cancellationToken)
    {
        if (!Request.Cookies.TryGetValue(RefreshCookie, out var rawToken) || string.IsNullOrWhiteSpace(rawToken)) return Unauthorized();
        var hash = tokenService.HashRefreshToken(rawToken);
        var stored = await dbContext.RefreshTokens.FirstOrDefaultAsync(x => x.TokenHash == hash, cancellationToken);
        if (stored is null) return Unauthorized();
        if (stored.RevokedAtUtc is not null)
        {
            var family = await dbContext.RefreshTokens.Where(x => x.UserId == stored.UserId && x.FamilyId == stored.FamilyId && x.RevokedAtUtc == null).ToListAsync(cancellationToken);
            family.ForEach(x => { x.RevokedAtUtc = DateTimeOffset.UtcNow; x.RevokedByIp = Ip(); });
            await dbContext.SaveChangesAsync(cancellationToken);
            DeleteRefreshCookie();
            return Unauthorized(new { message = "Refresh token reuse detected. All sessions in this token family were revoked." });
        }
        if (!stored.IsActive) { DeleteRefreshCookie(); return Unauthorized(); }
        var user = await userManager.FindByIdAsync(stored.UserId);
        if (user is null || !user.IsActive) { DeleteRefreshCookie(); return Unauthorized(); }
        return await IssueSessionAsync(user, stored, cancellationToken);
    }

    [HttpPost("logout")]
    public async Task<IActionResult> Logout(CancellationToken cancellationToken)
    {
        if (Request.Cookies.TryGetValue(RefreshCookie, out var rawToken) && !string.IsNullOrWhiteSpace(rawToken))
        {
            var hash = tokenService.HashRefreshToken(rawToken);
            var stored = await dbContext.RefreshTokens.FirstOrDefaultAsync(x => x.TokenHash == hash, cancellationToken);
            if (stored is not null && stored.RevokedAtUtc is null)
            {
                stored.RevokedAtUtc = DateTimeOffset.UtcNow;
                stored.RevokedByIp = Ip();
                await dbContext.SaveChangesAsync(cancellationToken);
            }
        }
        DeleteRefreshCookie();
        return NoContent();
    }

    [HttpPost("logout-all")]
    [Authorize]
    public async Task<IActionResult> LogoutAll(CancellationToken cancellationToken)
    {
        var userId = userManager.GetUserId(User)!;
        var active = await dbContext.RefreshTokens.Where(x => x.UserId == userId && x.RevokedAtUtc == null).ToListAsync(cancellationToken);
        active.ForEach(x => { x.RevokedAtUtc = DateTimeOffset.UtcNow; x.RevokedByIp = Ip(); });
        await dbContext.SaveChangesAsync(cancellationToken);
        DeleteRefreshCookie();
        return NoContent();
    }

    [HttpPost("forgot-password")]
    [AllowAnonymous]
    public async Task<IActionResult> ForgotPassword(ForgotPasswordRequest request, CancellationToken cancellationToken)
    {
        var user = await userManager.FindByEmailAsync(request.Email.Trim());
        if (user is not null && user.EmailConfirmed)
        {
            var token = await userManager.GeneratePasswordResetTokenAsync(user);
            var url = $"{configuration["Client:BaseUrl"]}/reset-password?email={Uri.EscapeDataString(user.Email!)}&token={Uri.EscapeDataString(token)}";
            await emailSender.SendAsync(user.Email!, "Reset your password", $"<p>Reset your password by opening <a href=\"{WebUtility.HtmlEncode(url)}\">this link</a>.</p>", cancellationToken);
        }
        return Accepted(new { message = "If the account exists, password-reset instructions have been sent." });
    }

    [HttpPost("reset-password")]
    [AllowAnonymous]
    public async Task<IActionResult> ResetPassword(ResetPasswordRequest request)
    {
        var user = await userManager.FindByEmailAsync(request.Email.Trim());
        if (user is null) return BadRequest(new { message = "The reset request is invalid." });
        var result = await userManager.ResetPasswordAsync(user, request.Token, request.NewPassword);
        return result.Succeeded ? Ok(new { message = "Password reset completed." }) : BadRequest(ToValidationProblem(result));
    }

    [HttpPost("change-password")]
    [Authorize]
    public async Task<IActionResult> ChangePassword(ChangePasswordRequest request)
    {
        var user = await userManager.GetUserAsync(User) ?? throw new InvalidOperationException("User not found.");
        var result = await userManager.ChangePasswordAsync(user, request.CurrentPassword, request.NewPassword);
        return result.Succeeded ? NoContent() : BadRequest(ToValidationProblem(result));
    }

    [HttpGet("me")]
    [Authorize]
    public async Task<ActionResult<UserSummary>> Me()
    {
        var user = await userManager.GetUserAsync(User) ?? throw new InvalidOperationException("User not found.");
        return Ok(await MapUserAsync(user));
    }

    private async Task<ActionResult<AuthResponse>> IssueSessionAsync(ApplicationUser user, RefreshToken? previous, CancellationToken cancellationToken)
    {
        var access = await tokenService.CreateAccessTokenAsync(user.Id, cancellationToken);
        var refresh = tokenService.CreateRefreshToken();
        var familyId = previous?.FamilyId ?? refresh.FamilyId;
        if (previous is not null)
        {
            previous.RevokedAtUtc = DateTimeOffset.UtcNow;
            previous.RevokedByIp = Ip();
            previous.ReplacedByTokenHash = refresh.Hash;
        }
        dbContext.RefreshTokens.Add(new RefreshToken
        {
            UserId = user.Id,
            TokenHash = refresh.Hash,
            FamilyId = familyId,
            ExpiresAtUtc = refresh.ExpiresAtUtc,
            CreatedByIp = Ip()
        });
        await dbContext.SaveChangesAsync(cancellationToken);
        SetRefreshCookie(refresh.Token, refresh.ExpiresAtUtc);
        return Ok(new AuthResponse(access.Token, access.ExpiresAtUtc, await MapUserAsync(user)));
    }

    private async Task<UserSummary> MapUserAsync(ApplicationUser user)
        => new(user.Id, user.Email ?? string.Empty, user.DisplayName, user.ProfileImageUrl, await userManager.GetRolesAsync(user), user.EmailConfirmed, user.IsActive);

    private void SetRefreshCookie(string token, DateTimeOffset expires)
        => Response.Cookies.Append(RefreshCookie, token, new CookieOptions
        {
            HttpOnly = true,
            Secure = !HttpContext.RequestServices.GetRequiredService<IWebHostEnvironment>().IsDevelopment(),
            SameSite = SameSiteMode.Lax,
            Expires = expires,
            Path = "/api/v1/auth"
        });

    private void DeleteRefreshCookie() => Response.Cookies.Delete(RefreshCookie, new CookieOptions { Path = "/api/v1/auth" });
    private string Ip() => HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";

    private static ValidationProblemDetails ToValidationProblem(IdentityResult result)
        => new(result.Errors.GroupBy(x => x.Code).ToDictionary(x => x.Key, x => x.Select(e => e.Description).ToArray()))
        { Status = 400, Title = "Identity validation failed" };
}
