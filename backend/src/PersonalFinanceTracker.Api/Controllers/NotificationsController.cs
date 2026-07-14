using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PersonalFinanceTracker.Application.Abstractions;
using PersonalFinanceTracker.Application.Common.Models;
using PersonalFinanceTracker.Application.DTOs;
using PersonalFinanceTracker.Application.Services;

namespace PersonalFinanceTracker.Api.Controllers;

[Authorize]
[Route("api/v1/notifications")]
public sealed class NotificationsController(ICurrentUserService currentUser, INotificationService service) : ApiControllerBase(currentUser)
{
    [HttpGet]
    public async Task<ActionResult<PagedResult<NotificationDto>>> Get([FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken cancellationToken = default)
        => Ok(await service.GetAsync(UserId, page, pageSize, cancellationToken));
    [HttpGet("unread-count")]
    public async Task<ActionResult<int>> Unread(CancellationToken cancellationToken) => Ok(await service.GetUnreadCountAsync(UserId, cancellationToken));
    [HttpPut("{id:guid}/read")]
    public async Task<IActionResult> MarkRead(Guid id, CancellationToken cancellationToken) { await service.MarkReadAsync(UserId, id, cancellationToken); return NoContent(); }
    [HttpPut("read-all")]
    public async Task<IActionResult> MarkAll(CancellationToken cancellationToken) { await service.MarkAllReadAsync(UserId, cancellationToken); return NoContent(); }
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken) { await service.DeleteAsync(UserId, id, cancellationToken); return NoContent(); }
}
