using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PersonalFinanceTracker.Persistence.Identity;
using PersonalFinanceTracker.Persistence.Persistence;

namespace PersonalFinanceTracker.Api.Controllers;

[ApiController]
[Route("api/v1/admin")]
[Authorize(Roles = "Admin")]
public sealed class AdminController(UserManager<ApplicationUser> userManager, ApplicationDbContext dbContext) : ControllerBase
{
    [HttpGet("stats")]
    public async Task<ActionResult<object>> Stats(CancellationToken cancellationToken)
    {
        var users = await userManager.Users.CountAsync(cancellationToken);
        var active = await userManager.Users.CountAsync(x => x.IsActive, cancellationToken);
        var transactions = await dbContext.FinanceTransactions.IgnoreQueryFilters().CountAsync(x => !x.IsDeleted, cancellationToken);
        var income = await dbContext.FinanceTransactions.IgnoreQueryFilters().Where(x => !x.IsDeleted && x.Type == Domain.Enums.TransactionType.Income).SumAsync(x => (decimal?)x.Amount, cancellationToken) ?? 0;
        var expenses = await dbContext.FinanceTransactions.IgnoreQueryFilters().Where(x => !x.IsDeleted && x.Type == Domain.Enums.TransactionType.Expense).SumAsync(x => (decimal?)x.Amount, cancellationToken) ?? 0;
        return Ok(new { users, activeUsers = active, inactiveUsers = users - active, transactions, income, expenses });
    }

    [HttpGet("users")]
    public async Task<ActionResult<object>> Users([FromQuery] string? search, [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken cancellationToken = default)
    {
        page = Math.Max(1, page); pageSize = Math.Clamp(pageSize, 1, 100);
        var query = userManager.Users.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(search)) query = query.Where(x => x.Email!.Contains(search) || x.DisplayName.Contains(search));
        var total = await query.CountAsync(cancellationToken);
        var users = await query.OrderByDescending(x => x.CreatedAtUtc).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(cancellationToken);
        var output = new List<object>();
        foreach (var user in users) output.Add(new { user.Id, user.Email, user.DisplayName, user.IsActive, user.EmailConfirmed, user.CreatedAtUtc, roles = await userManager.GetRolesAsync(user) });
        return Ok(new { items = output, page, pageSize, totalCount = total, totalPages = (int)Math.Ceiling(total / (double)pageSize) });
    }

    [HttpPut("users/{id}/status")]
    public async Task<IActionResult> Status(string id, [FromBody] bool isActive, CancellationToken cancellationToken)
    {
        var user = await userManager.FindByIdAsync(id);
        if (user is null) return NotFound();
        user.IsActive = isActive;
        if (!isActive) await userManager.UpdateSecurityStampAsync(user);
        await userManager.UpdateAsync(user);
        dbContext.AuditLogs.Add(new Domain.Entities.AuditLog { UserId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value, Action = isActive ? "ActivateUser" : "DeactivateUser", EntityType = nameof(ApplicationUser), EntityId = user.Id, IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString() });
        await dbContext.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [HttpPut("users/{id}/roles")]
    public async Task<IActionResult> Roles(string id, [FromBody] string[] roles, CancellationToken cancellationToken)
    {
        var allowed = new HashSet<string>(new[] { "User", "Admin" }, StringComparer.OrdinalIgnoreCase);
        if (roles.Any(x => !allowed.Contains(x))) return BadRequest(new { message = "Unsupported role." });
        var user = await userManager.FindByIdAsync(id);
        if (user is null) return NotFound();
        var current = await userManager.GetRolesAsync(user);
        await userManager.RemoveFromRolesAsync(user, current.Except(roles, StringComparer.OrdinalIgnoreCase));
        await userManager.AddToRolesAsync(user, roles.Except(current, StringComparer.OrdinalIgnoreCase));
        dbContext.AuditLogs.Add(new Domain.Entities.AuditLog { UserId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value, Action = "UpdateRoles", EntityType = nameof(ApplicationUser), EntityId = user.Id, Details = string.Join(",", roles), IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString() });
        await dbContext.SaveChangesAsync(cancellationToken);
        return NoContent();
    }
}
