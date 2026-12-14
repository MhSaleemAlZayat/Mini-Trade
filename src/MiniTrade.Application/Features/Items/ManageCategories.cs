using FluentValidation;
using MiniTrade.Application.Abstractions.Persistence;
using MiniTrade.Application.Abstractions.Security;
using MiniTrade.Application.Abstractions.Time;
using MiniTrade.Application.Common;
using MiniTrade.Application.DTOs;
using MiniTrade.Application.Validators;
using MiniTrade.Domain.Common;
using MiniTrade.Domain.Entities;
using MiniTrade.Domain.ValueObjects;

namespace MiniTrade.Application.Features.Items;

public sealed record ListCategoriesQuery(bool IncludeInactive = false);
public sealed record CreateCategoryCommand(string Name, string? Description = null);
public sealed record GetOrCreateCategoryCommand(string Name);
public sealed record UpdateCategoryCommand(Guid Id, string Name, string? Description = null);
public sealed record ArchiveCategoryCommand(Guid Id, bool IsActive);
public sealed record DeleteCategoryCommand(Guid Id);

public sealed class ListCategoriesHandler(ICategoryRepository categories, ICurrentUserService currentUser)
{
    public async Task<Result<IReadOnlyList<CatalogTagDto>>> HandleAsync(ListCategoriesQuery query, CancellationToken ct)
    {
        var auth = AuthGuard.EnsureAuthenticated(currentUser);
        if (auth.IsFailure) return auth.Error;

        var list = await categories.ListAsync(query.IncludeInactive, ct);
        return list.Select(c => c.ToDto()).ToList();
    }
}

public sealed class CreateCategoryHandler(
    ICategoryRepository categories,
    IUnitOfWork unitOfWork,
    ICurrentUserService currentUser,
    IDateTimeProvider clock,
    IValidator<CreateCategoryCommand> validator)
{
    public async Task<Result<CatalogTagDto>> HandleAsync(CreateCategoryCommand command, CancellationToken ct)
    {
        var auth = AuthGuard.EnsureAuthenticated(currentUser);
        if (auth.IsFailure) return auth.Error;

        var validation = await validator.ValidateToResultAsync(command, ct);
        if (validation.IsFailure) return validation.Error;

        var name = TagName.Create(command.Name).Value;
        if (await categories.GetByNormalizedNameAsync(name.Normalized, ct) is not null)
        {
            return Error.Conflict("Catalog.DuplicateName", "A category with this name already exists.");
        }

        var category = Category.Create(name, command.Description, clock.UtcNow);
        await categories.AddAsync(category, ct);
        await unitOfWork.SaveChangesAsync(ct);
        return category.ToDto();
    }
}

public sealed class GetOrCreateCategoryHandler(
    ICategoryRepository categories,
    IUnitOfWork unitOfWork,
    ICurrentUserService currentUser,
    IDateTimeProvider clock)
{
    public async Task<Result<CatalogTagDto>> HandleAsync(GetOrCreateCategoryCommand command, CancellationToken ct)
    {
        var auth = AuthGuard.EnsureAuthenticated(currentUser);
        if (auth.IsFailure) return auth.Error;

        var nameResult = TagName.Create(command.Name);
        if (nameResult.IsFailure) return nameResult.Error;

        var existing = await categories.GetByNormalizedNameAsync(nameResult.Value.Normalized, ct);
        if (existing is not null)
        {
            if (!existing.IsActive)
            {
                existing.SetActive(true);
                await unitOfWork.SaveChangesAsync(ct);
            }
            return existing.ToDto();
        }

        var created = Category.Create(nameResult.Value, null, clock.UtcNow);
        await categories.AddAsync(created, ct);
        await unitOfWork.SaveChangesAsync(ct);
        return created.ToDto();
    }
}

public sealed class UpdateCategoryHandler(
    ICategoryRepository categories,
    IUnitOfWork unitOfWork,
    ICurrentUserService currentUser,
    IValidator<UpdateCategoryCommand> validator)
{
    public async Task<Result<CatalogTagDto>> HandleAsync(UpdateCategoryCommand command, CancellationToken ct)
    {
        var auth = AuthGuard.EnsureAuthenticated(currentUser);
        if (auth.IsFailure) return auth.Error;

        var validation = await validator.ValidateToResultAsync(command, ct);
        if (validation.IsFailure) return validation.Error;

        var category = await categories.GetByIdAsync(command.Id, ct);
        if (category is null) return Error.NotFound("Catalog.CategoryNotFound", "Category was not found.");

        var name = TagName.Create(command.Name).Value;
        var conflict = await categories.GetByNormalizedNameAsync(name.Normalized, ct);
        if (conflict is not null && conflict.Id != category.Id)
        {
            return Error.Conflict("Catalog.DuplicateName", "A category with this name already exists.");
        }

        category.Update(name, command.Description);
        await unitOfWork.SaveChangesAsync(ct);
        return category.ToDto();
    }
}

public sealed class ArchiveCategoryHandler(
    ICategoryRepository categories,
    IUnitOfWork unitOfWork,
    ICurrentUserService currentUser)
{
    public async Task<Result<CatalogTagDto>> HandleAsync(ArchiveCategoryCommand command, CancellationToken ct)
    {
        var auth = AuthGuard.EnsureAuthenticated(currentUser);
        if (auth.IsFailure) return auth.Error;

        var category = await categories.GetByIdAsync(command.Id, ct);
        if (category is null) return Error.NotFound("Catalog.CategoryNotFound", "Category was not found.");

        category.SetActive(command.IsActive);
        await unitOfWork.SaveChangesAsync(ct);
        return category.ToDto();
    }
}

public sealed class DeleteCategoryHandler(
    ICategoryRepository categories,
    IUnitOfWork unitOfWork,
    ICurrentUserService currentUser)
{
    public async Task<Result> HandleAsync(DeleteCategoryCommand command, CancellationToken ct)
    {
        var auth = AuthGuard.EnsureAuthenticated(currentUser);
        if (auth.IsFailure) return auth;

        var category = await categories.GetByIdAsync(command.Id, ct);
        if (category is null) return Error.NotFound("Catalog.CategoryNotFound", "Category was not found.");

        if (await categories.IsAssignedToAnyItemAsync(command.Id, ct))
        {
            return Error.Conflict("Catalog.TagInUse", "Cannot delete a category assigned to existing items. Archive it instead.");
        }

        categories.Remove(category);
        await unitOfWork.SaveChangesAsync(ct);
        return Result.Success();
    }
}
