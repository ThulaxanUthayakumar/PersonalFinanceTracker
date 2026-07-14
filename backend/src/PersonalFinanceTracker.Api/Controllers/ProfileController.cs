using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PersonalFinanceTracker.Api.Models;
using PersonalFinanceTracker.Application.Abstractions;
using PersonalFinanceTracker.Domain.Entities;
using PersonalFinanceTracker.Persistence.Identity;
using PersonalFinanceTracker.Persistence.Persistence;

namespace PersonalFinanceTracker.Api.Controllers;

[Authorize]
[Route("api/v1/profile")]
public sealed class ProfileController(
    ICurrentUserService currentUser,
    UserManager<ApplicationUser> userManager,
    ApplicationDbContext dbContext,
    IFileStorageService fileStorage) : ApiControllerBase(currentUser)
{
    [HttpGet]
    public async Task<ActionResult<object>> Get(CancellationToken cancellationToken)
    {
        var user = await userManager.FindByIdAsync(UserId) ?? throw new InvalidOperationException("User not found.");
        var preferences = await dbContext.UserPreferences.AsNoTracking().FirstOrDefaultAsync(x => x.UserId == UserId, cancellationToken)
            ?? new UserPreference { UserId = UserId };
        return Ok(new { user.Id, user.Email, user.DisplayName, user.ProfileImageUrl, preferences.Currency, preferences.Language, preferences.Theme, preferences.BudgetAlertsEnabled, preferences.GoalAlertsEnabled, preferences.MonthlyReminderEnabled });
    }

    [HttpPut]
    public async Task<IActionResult> Update(UpdateProfileRequest request)
    {
        var user = await userManager.FindByIdAsync(UserId) ?? throw new InvalidOperationException("User not found.");
        user.DisplayName = request.DisplayName.Trim();
        var result = await userManager.UpdateAsync(user);
        return result.Succeeded ? NoContent() : BadRequest(result.Errors);
    }

    [HttpPut("preferences")]
    public async Task<IActionResult> UpdatePreferences(UpdatePreferencesRequest request, CancellationToken cancellationToken)
    {
        if (request.Currency.Length != 3 || !new[] { "light", "dark", "system" }.Contains(request.Theme, StringComparer.OrdinalIgnoreCase)) return BadRequest(new { message = "Invalid preferences." });
        var entity = await dbContext.UserPreferences.FirstOrDefaultAsync(x => x.UserId == UserId, cancellationToken);
        if (entity is null) { entity = new UserPreference { UserId = UserId }; dbContext.UserPreferences.Add(entity); }
        var normalizedCurrency = request.Currency.ToUpperInvariant();
        if (!string.Equals(entity.Currency, normalizedCurrency, StringComparison.OrdinalIgnoreCase))
        {
            var hasFinancialData = await dbContext.FinanceTransactions.IgnoreQueryFilters().AnyAsync(x => x.UserId == UserId, cancellationToken)
                || await dbContext.Budgets.AnyAsync(x => x.UserId == UserId, cancellationToken)
                || await dbContext.SavingsGoals.AnyAsync(x => x.UserId == UserId, cancellationToken);
            if (hasFinancialData) return Conflict(new { message = "Currency cannot be changed after financial records exist because this application does not perform foreign-exchange conversion." });
        }
        entity.Currency = normalizedCurrency;
        entity.Language = request.Language.Trim().ToLowerInvariant();
        entity.Theme = request.Theme.Trim().ToLowerInvariant();
        entity.BudgetAlertsEnabled = request.BudgetAlertsEnabled;
        entity.GoalAlertsEnabled = request.GoalAlertsEnabled;
        entity.MonthlyReminderEnabled = request.MonthlyReminderEnabled;
        await dbContext.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [HttpPost("picture")]
    [RequestSizeLimit(3 * 1024 * 1024)]
    public async Task<ActionResult<object>> UploadPicture(IFormFile file, CancellationToken cancellationToken)
    {
        if (file.Length is <= 0 or > 3 * 1024 * 1024 || file.ContentType is not ("image/jpeg" or "image/png")) return BadRequest(new { message = "Only JPG/PNG files up to 3 MB are allowed." });
        await using var stream = file.OpenReadStream();
        var stored = await fileStorage.SaveAsync(stream, file.FileName, file.ContentType, $"profiles/{UserId}", cancellationToken);
        var user = await userManager.FindByIdAsync(UserId) ?? throw new InvalidOperationException("User not found.");
        user.ProfileImageUrl = stored.RelativePath;
        await userManager.UpdateAsync(user);
        return Ok(new { user.ProfileImageUrl });
    }

    [HttpDelete("account")]
    public async Task<IActionResult> Deactivate()
    {
        var user = await userManager.FindByIdAsync(UserId) ?? throw new InvalidOperationException("User not found.");
        user.IsActive = false;
        await userManager.UpdateSecurityStampAsync(user);
        await userManager.UpdateAsync(user);
        return NoContent();
    }
}
