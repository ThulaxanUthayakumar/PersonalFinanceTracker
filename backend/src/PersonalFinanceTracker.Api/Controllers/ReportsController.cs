using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PersonalFinanceTracker.Application.Abstractions;
using PersonalFinanceTracker.Application.DTOs;
using PersonalFinanceTracker.Application.Services;

namespace PersonalFinanceTracker.Api.Controllers;

[Authorize]
[Route("api/v1/reports")]
public sealed class ReportsController(ICurrentUserService currentUser, IReportService service) : ApiControllerBase(currentUser)
{
    [HttpGet]
    public async Task<ActionResult<ReportDto>> Get([FromQuery] DateTimeOffset fromUtc, [FromQuery] DateTimeOffset toUtc, CancellationToken cancellationToken)
        => Ok(await service.GetAsync(UserId, fromUtc, toUtc, cancellationToken));
}
