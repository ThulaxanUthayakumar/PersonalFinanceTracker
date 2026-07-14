using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PersonalFinanceTracker.Application.Abstractions;
using PersonalFinanceTracker.Application.DTOs;
using PersonalFinanceTracker.Application.Services;

namespace PersonalFinanceTracker.Api.Controllers;

[Authorize]
[Route("api/v1/savings-goals")]
public sealed class SavingsGoalsController(ICurrentUserService currentUser, ISavingsGoalService service) : ApiControllerBase(currentUser)
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<SavingsGoalDto>>> Get(CancellationToken cancellationToken) => Ok(await service.GetAsync(UserId, cancellationToken));
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<SavingsGoalDto>> GetById(Guid id, CancellationToken cancellationToken) => Ok(await service.GetByIdAsync(UserId, id, cancellationToken));
    [HttpPost]
    public async Task<ActionResult<SavingsGoalDto>> Create(UpsertSavingsGoalRequest request, CancellationToken cancellationToken)
    {
        var result = await service.CreateAsync(UserId, request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
    }
    [HttpPut("{id:guid}")]
    public async Task<ActionResult<SavingsGoalDto>> Update(Guid id, UpsertSavingsGoalRequest request, CancellationToken cancellationToken) => Ok(await service.UpdateAsync(UserId, id, request, cancellationToken));
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken) { await service.DeleteAsync(UserId, id, cancellationToken); return NoContent(); }
    [HttpPost("{id:guid}/contributions")]
    public async Task<ActionResult<SavingsGoalDto>> AddContribution(Guid id, AddContributionRequest request, CancellationToken cancellationToken) => Ok(await service.AddContributionAsync(UserId, id, request, cancellationToken));
    [HttpDelete("{goalId:guid}/contributions/{contributionId:guid}")]
    public async Task<IActionResult> DeleteContribution(Guid goalId, Guid contributionId, CancellationToken cancellationToken) { await service.DeleteContributionAsync(UserId, goalId, contributionId, cancellationToken); return NoContent(); }
}
