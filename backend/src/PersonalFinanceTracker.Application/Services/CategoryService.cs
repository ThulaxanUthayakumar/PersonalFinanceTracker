using AutoMapper;
using Microsoft.EntityFrameworkCore;
using PersonalFinanceTracker.Application.Abstractions;
using PersonalFinanceTracker.Application.Common.Exceptions;
using PersonalFinanceTracker.Application.DTOs;
using PersonalFinanceTracker.Domain.Entities;

namespace PersonalFinanceTracker.Application.Services;

public sealed class CategoryService(
    IRepository<Category> categories,
    IRepository<FinanceTransaction> transactions,
    IUnitOfWork unitOfWork,
    IMapper mapper) : ICategoryService
{
    public async Task<IReadOnlyList<CategoryDto>> GetAsync(string userId, CancellationToken cancellationToken = default)
    {
        var entities = await categories.Query()
            .Where(x => x.IsActive && (x.IsSystem || x.UserId == userId))
            .OrderBy(x => x.Type)
            .ThenBy(x => x.Name)
            .ToListAsync(cancellationToken);

        return mapper.Map<IReadOnlyList<CategoryDto>>(entities);
    }

    public async Task<CategoryDto> CreateAsync(string userId, UpsertCategoryRequest request, CancellationToken cancellationToken = default)
    {
        var normalizedName = request.Name.Trim();
        var duplicate = await categories.AnyAsync(
            x => x.IsActive && x.Type == request.Type && x.Name == normalizedName && (x.IsSystem || x.UserId == userId),
            cancellationToken);

        if (duplicate)
        {
            throw new ConflictException("A category with the same name and type already exists.");
        }

        var entity = new Category
        {
            UserId = userId,
            Name = normalizedName,
            Type = request.Type,
            Icon = request.Icon?.Trim(),
            Color = request.Color?.Trim(),
            IsSystem = false,
            IsActive = true
        };

        await categories.AddAsync(entity, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return mapper.Map<CategoryDto>(entity);
    }

    public async Task<CategoryDto> UpdateAsync(string userId, Guid id, UpsertCategoryRequest request, CancellationToken cancellationToken = default)
    {
        var entity = await categories.Query(false).FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException("Category not found.");

        if (entity.IsSystem || entity.UserId != userId)
        {
            throw new ForbiddenException("System categories or another user's categories cannot be changed.");
        }

        var normalizedName = request.Name.Trim();
        var duplicate = await categories.AnyAsync(
            x => x.Id != id && x.IsActive && x.Type == request.Type && x.Name == normalizedName && (x.IsSystem || x.UserId == userId),
            cancellationToken);

        if (duplicate)
        {
            throw new ConflictException("A category with the same name and type already exists.");
        }

        entity.Name = normalizedName;
        entity.Type = request.Type;
        entity.Icon = request.Icon?.Trim();
        entity.Color = request.Color?.Trim();
        categories.Update(entity);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return mapper.Map<CategoryDto>(entity);
    }

    public async Task DeleteAsync(string userId, Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await categories.Query(false).FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException("Category not found.");

        if (entity.IsSystem || entity.UserId != userId)
        {
            throw new ForbiddenException("System categories or another user's categories cannot be deleted.");
        }

        var inUse = await transactions.AnyAsync(x => x.UserId == userId && x.CategoryId == id && !x.IsDeleted, cancellationToken);
        if (inUse)
        {
            entity.IsActive = false;
            categories.Update(entity);
        }
        else
        {
            categories.Remove(entity);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
