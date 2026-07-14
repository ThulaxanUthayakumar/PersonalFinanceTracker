using Microsoft.AspNetCore.Mvc;
using PersonalFinanceTracker.Application.Abstractions;

namespace PersonalFinanceTracker.Api.Controllers;

[ApiController]
public abstract class ApiControllerBase(ICurrentUserService currentUser) : ControllerBase
{
    protected string UserId => currentUser.UserId ?? throw new UnauthorizedAccessException("Authentication is required.");
}
