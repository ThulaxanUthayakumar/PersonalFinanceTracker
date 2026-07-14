using System.Security.Claims;
using PersonalFinanceTracker.Application.Abstractions;

namespace PersonalFinanceTracker.Api.Services;

public sealed class CurrentUserService(IHttpContextAccessor accessor) : ICurrentUserService
{
    public string? UserId => accessor.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier);
    public bool IsAuthenticated => accessor.HttpContext?.User.Identity?.IsAuthenticated == true;
    public bool IsInRole(string role) => accessor.HttpContext?.User.IsInRole(role) == true;
}
