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

public sealed record ListItemTypesQuery(bool IncludeInactive = false);
public sealed record CreateItemTypeCommand(string Name, string? Description = null);
public sealed record GetOrCreateItemTypeCommand(string Name);
public sealed record UpdateItemTypeCommand(Guid Id, string Name, string? Description = null);
public sealed record ArchiveItemTypeCommand(Guid Id, bool IsActive);
public sealed record DeleteItemTypeCommand(Guid Id);

public sealed class ListItemTypesHandler(IItemTypeRepository itemTypes, ICurrentUserService currentUser)
{
    public async Task<Result<IReadOnlyList<CatalogTagDto>>> HandleAsync(ListItemTypesQuery query, CancellationToken ct)
    {
        var auth = AuthGuard.EnsureAuthenticated(currentUser);
        if (auth.IsFailure) return auth.Error;

        var list = await itemTypes.ListAsync(query.IncludeInactive, ct);
        return list.Select(t => t.ToDto()).ToList();
    }
}

public sealed class CreateItemTypeHandler(
    IItemTypeRepository itemTypes,
    IUnitOfWork unitOfWork,
    ICurrentUserService currentUser,
    IDateTimeProvider clock,
    IValidator<CreateItemTypeCommand> validator)
{
    public async Task<Result<CatalogTagDto>> HandleAsync(CreateItemTypeCommand command, CancellationToken ct)
    {
        var auth = AuthGuard.EnsureAuthenticated(currentUser);
        if (auth.IsFailure) return auth.Error;

        var validation = await validator.ValidateToResultAsync(command, ct);
        if (validation.IsFailure) return validation.Error;

        var name = TagName.Create(command.Name).Value;
        if (await itemTypes.GetByNormalizedNameAsync(name.Normalized, ct) is not null)
        {
            return Error.Conflict("Catalog.DuplicateName", "An item type with this name already exists.");
        }

        var itemType = ItemType.Create(name, command.Description, clock.UtcNow);
        await itemTypes.AddAsync(itemType, ct);
        await unitOfWork.SaveChangesAsync(ct);
        return itemType.ToDto();
    }
}

public sealed class GetOrCreateItemTypeHandler(
    IItemTypeRepository itemTypes,
    IUnitOfWork unitOfWork,
    ICurrentUserService currentUser,
    IDateTimeProvider clock)
{
    public async Task<Result<CatalogTagDto>> HandleAsync(GetOrCreateItemTypeCommand command, CancellationToken ct)
    {
        var auth = AuthGuard.EnsureAuthenticated(currentUser);
        if (auth.IsFailure) return auth.Error;

        var nameResult = TagName.Create(command.Name);
        if (nameResult.IsFailure) return nameResult.Error;

        var existing = await itemTypes.GetByNormalizedNameAsync(nameResult.Value.Normalized, ct);
        if (existing is not null)
        {
            if (!existing.IsActive)
            {
                existing.SetActive(true);
                await unitOfWork.SaveChangesAsync(ct);
            }
            return existing.ToDto();
        }

        var created = ItemType.Create(nameResult.Value, null, clock.UtcNow);
        await itemTypes.AddAsync(created, ct);
        await unitOfWork.SaveChangesAsync(ct);
        return created.ToDto();
    }
}

public sealed class UpdateItemTypeHandler(
    IItemTypeRepository itemTypes,
    IUnitOfWork unitOfWork,
    ICurrentUserService currentUser,
    IValidator<UpdateItemTypeCommand> validator)
{
    public async Task<Result<CatalogTagDto>> HandleAsync(UpdateItemTypeCommand command, CancellationToken ct)
    {
        var auth = AuthGuard.EnsureAuthenticated(currentUser);
        if (auth.IsFailure) return auth.Error;

        var validation = await validator.ValidateToResultAsync(command, ct);
        if (validation.IsFailure) return validation.Error;

        var itemType = await itemTypes.GetByIdAsync(command.Id, ct);
        if (itemType is null) return Error.NotFound("Catalog.ItemTypeNotFound", "Item type was not found.");

        var name = TagName.Create(command.Name).Value;
        var conflict = await itemTypes.GetByNormalizedNameAsync(name.Normalized, ct);
        if (conflict is not null && conflict.Id != itemType.Id)
        {
            return Error.Conflict("Catalog.DuplicateName", "An item type with this name already exists.");
        }

        itemType.Update(name, command.Description);
        await unitOfWork.SaveChangesAsync(ct);
        return itemType.ToDto();
    }
}

public sealed class ArchiveItemTypeHandler(
    IItemTypeRepository itemTypes,
    IUnitOfWork unitOfWork,
    ICurrentUserService currentUser)
{
    public async Task<Result<CatalogTagDto>> HandleAsync(ArchiveItemTypeCommand command, CancellationToken ct)
    {
        var auth = AuthGuard.EnsureAuthenticated(currentUser);
        if (auth.IsFailure) return auth.Error;

        var itemType = await itemTypes.GetByIdAsync(command.Id, ct);
        if (itemType is null) return Error.NotFound("Catalog.ItemTypeNotFound", "Item type was not found.");

        itemType.SetActive(command.IsActive);
        await unitOfWork.SaveChangesAsync(ct);
        return itemType.ToDto();
    }
}

public sealed class DeleteItemTypeHandler(
    IItemTypeRepository itemTypes,
    IUnitOfWork unitOfWork,
    ICurrentUserService currentUser)
{
    public async Task<Result> HandleAsync(DeleteItemTypeCommand command, CancellationToken ct)
    {
        var auth = AuthGuard.EnsureAuthenticated(currentUser);
        if (auth.IsFailure) return auth;

        var itemType = await itemTypes.GetByIdAsync(command.Id, ct);
        if (itemType is null) return Error.NotFound("Catalog.ItemTypeNotFound", "Item type was not found.");

        if (await itemTypes.IsAssignedToAnyItemAsync(command.Id, ct))
        {
            return Error.Conflict("Catalog.TagInUse", "Cannot delete an item type assigned to existing items. Archive it instead.");
        }

        itemTypes.Remove(itemType);
        await unitOfWork.SaveChangesAsync(ct);
        return Result.Success();
    }
}
