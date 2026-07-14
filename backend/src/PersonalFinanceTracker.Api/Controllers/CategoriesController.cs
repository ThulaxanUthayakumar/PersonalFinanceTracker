using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PersonalFinanceTracker.Application.Abstractions;
using PersonalFinanceTracker.Application.DTOs;
using PersonalFinanceTracker.Application.Services;

namespace PersonalFinanceTracker.Api.Controllers;

[Authorize]
[Route("api/v1/categories")]
public sealed class CategoriesController(ICurrentUserService currentUser, ICategoryService service) : ApiControllerBase(currentUser)
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<CategoryDto>>> Get(CancellationToken cancellationToken)
        => Ok(await service.GetAsync(UserId, cancellationToken));

    [HttpPost]
    public async Task<ActionResult<CategoryDto>> Create(UpsertCategoryRequest request, CancellationToken cancellationToken)
    {
        var result = await service.CreateAsync(UserId, request, cancellationToken);
        return CreatedAtAction(nameof(Get), new { id = result.Id }, result);
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<CategoryDto>> Update(Guid id, UpsertCategoryRequest request, CancellationToken cancellationToken)
        => Ok(await service.UpdateAsync(UserId, id, request, cancellationToken));

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await service.DeleteAsync(UserId, id, cancellationToken);
        return NoContent();
    }
}
