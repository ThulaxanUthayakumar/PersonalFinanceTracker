using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PersonalFinanceTracker.Application.Abstractions;
using PersonalFinanceTracker.Application.DTOs;
using PersonalFinanceTracker.Application.Services;

namespace PersonalFinanceTracker.Api.Controllers;

[Authorize]
[Route("api/v1/dashboard")]
public sealed class DashboardController(ICurrentUserService currentUser, IDashboardService service) : ApiControllerBase(currentUser)
{
    [HttpGet]
    public async Task<ActionResult<DashboardDto>> Get([FromQuery] DateTimeOffset? monthUtc, CancellationToken cancellationToken)
        => Ok(await service.GetAsync(UserId, monthUtc, cancellationToken));
}
