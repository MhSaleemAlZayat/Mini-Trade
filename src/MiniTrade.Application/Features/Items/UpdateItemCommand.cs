using FluentValidation;
using Microsoft.Extensions.Logging;
using MiniTrade.Application.Abstractions.Persistence;
using MiniTrade.Application.Abstractions.Security;
using MiniTrade.Application.Abstractions.Time;
using MiniTrade.Application.Common;
using MiniTrade.Application.DTOs;
using MiniTrade.Application.Validators;
using MiniTrade.Domain.Common;
using MiniTrade.Domain.ValueObjects;

namespace MiniTrade.Application.Features.Items;

public sealed record UpdateItemCommand(
    Guid Id,
    string Sku,
    string Name,
    string Unit,
    string? Description,
    bool CanPurchase,
    bool CanManufacture,
    bool CanSell,
    decimal DefaultSalePrice,
    decimal ReorderLevel,
    IReadOnlyList<Guid>? CategoryIds = null,
    IReadOnlyList<string>? NewCategoryNames = null,
    IReadOnlyList<Guid>? ItemTypeIds = null,
    IReadOnlyList<string>? NewItemTypeNames = null);

public sealed class UpdateItemHandler(
    IItemRepository items,
    ICategoryRepository categories,
    IItemTypeRepository itemTypes,
    IUnitOfWork unitOfWork,
    ICurrentUserService currentUser,
    IDateTimeProvider clock,
    IValidator<UpdateItemCommand> validator,
    ILogger<UpdateItemHandler> logger)
{
    public async Task<Result<ItemSummaryDto>> HandleAsync(UpdateItemCommand command, CancellationToken ct)
    {
        var auth = AuthGuard.EnsureAuthenticated(currentUser);
        if (auth.IsFailure) return auth.Error;

        var validation = await validator.ValidateToResultAsync(command, ct);
        if (validation.IsFailure) return validation.Error;

        var item = await items.GetByIdAsync(command.Id, ct);
        if (item is null) return Error.NotFound("Inventory.ItemNotFound", "Item was not found.");

        var sku = Sku.Create(command.Sku).Value;
        var conflict = await items.GetByNormalizedSkuAsync(sku.Normalized, ct);
        if (conflict is not null && conflict.Id != item.Id)
        {
            return Error.Conflict("Inventory.DuplicateSku", "An item with this SKU already exists.");
        }

        var update = item.UpdateDetails(
            sku,
            command.Name,
            command.Unit,
            command.Description,
            command.CanPurchase,
            command.CanManufacture,
            command.CanSell,
            Money.FromDecimal(command.DefaultSalePrice),
            command.ReorderLevel);

        if (update.IsFailure) return update.Error;

        await using var tx = await unitOfWork.BeginTransactionAsync(ct);

        var tagsResult = await TagAssignmentResolver.ResolveTagsAsync(
            command.CategoryIds,
            command.NewCategoryNames,
            command.ItemTypeIds,
            command.NewItemTypeNames,
            categories,
            itemTypes,
            clock,
            ct);

        if (tagsResult.IsFailure) return tagsResult.Error;

        item.SetCategories(tagsResult.Value.CategoryLookup.Keys);
        item.SetItemTypes(tagsResult.Value.TypeLookup.Keys);

        await unitOfWork.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        logger.LogInformation("User {UserId} updated item {ItemId}", currentUser.UserId, item.Id);
        return item.ToDto(tagsResult.Value.CategoryLookup, tagsResult.Value.TypeLookup);
    }
}
