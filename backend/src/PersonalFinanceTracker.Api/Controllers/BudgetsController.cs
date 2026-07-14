using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PersonalFinanceTracker.Application.Abstractions;
using PersonalFinanceTracker.Application.DTOs;
using PersonalFinanceTracker.Application.Services;

namespace PersonalFinanceTracker.Api.Controllers;

[Authorize]
[Route("api/v1/budgets")]
public sealed class BudgetsController(ICurrentUserService currentUser, IBudgetService service) : ApiControllerBase(currentUser)
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<BudgetDto>>> Get(CancellationToken cancellationToken) => Ok(await service.GetAsync(UserId, cancellationToken));
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<BudgetDto>> GetById(Guid id, CancellationToken cancellationToken) => Ok(await service.GetByIdAsync(UserId, id, cancellationToken));
    [HttpPost]
    public async Task<ActionResult<BudgetDto>> Create(UpsertBudgetRequest request, CancellationToken cancellationToken)
    {
        var result = await service.CreateAsync(UserId, request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
    }
    [HttpPut("{id:guid}")]
    public async Task<ActionResult<BudgetDto>> Update(Guid id, UpsertBudgetRequest request, CancellationToken cancellationToken) => Ok(await service.UpdateAsync(UserId, id, request, cancellationToken));
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken) { await service.DeleteAsync(UserId, id, cancellationToken); return NoContent(); }
}
