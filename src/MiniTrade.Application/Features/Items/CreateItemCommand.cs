using FluentValidation;
using Microsoft.Extensions.Logging;
using MiniTrade.Application.Abstractions.Persistence;
using MiniTrade.Application.Abstractions.Security;
using MiniTrade.Application.Abstractions.Time;
using MiniTrade.Application.Common;
using MiniTrade.Application.DTOs;
using MiniTrade.Application.Validators;
using MiniTrade.Domain.Common;
using MiniTrade.Domain.Entities;
using MiniTrade.Domain.Enums;
using MiniTrade.Domain.ValueObjects;

namespace MiniTrade.Application.Features.Items;

public sealed record CreateItemCommand(
    string Sku,
    string Name,
    string Unit,
    string? Description,
    bool CanPurchase,
    bool CanManufacture,
    bool CanSell,
    decimal InitialQuantity,
    decimal InitialUnitCost,
    decimal DefaultSalePrice,
    decimal ReorderLevel,
    IReadOnlyList<Guid>? CategoryIds = null,
    IReadOnlyList<string>? NewCategoryNames = null,
    IReadOnlyList<Guid>? ItemTypeIds = null,
    IReadOnlyList<string>? NewItemTypeNames = null);

public sealed class CreateItemHandler(
    IItemRepository items,
    ICategoryRepository categories,
    IItemTypeRepository itemTypes,
    IUnitOfWork unitOfWork,
    ICurrentUserService currentUser,
    IDateTimeProvider clock,
    IValidator<CreateItemCommand> validator,
    ILogger<CreateItemHandler> logger)
{
    public async Task<Result<ItemSummaryDto>> HandleAsync(CreateItemCommand command, CancellationToken ct)
    {
        var auth = AuthGuard.EnsureAuthenticated(currentUser);
        if (auth.IsFailure) return auth.Error;

        var validation = await validator.ValidateToResultAsync(command, ct);
        if (validation.IsFailure) return validation.Error;

        var sku = Sku.Create(command.Sku).Value;
        if (await items.GetByNormalizedSkuAsync(sku.Normalized, ct) is not null)
        {
            return Error.Conflict("Inventory.DuplicateSku", "An item with this SKU already exists.");
        }

        var now = clock.UtcNow;
        var itemResult = Item.Create(
            sku,
            command.Name,
            command.Unit,
            command.Description,
            command.CanPurchase,
            command.CanManufacture,
            command.CanSell,
            command.InitialQuantity,
            Money.FromDecimal(command.InitialUnitCost),
            Money.FromDecimal(command.DefaultSalePrice),
            command.ReorderLevel,
            now);

        if (itemResult.IsFailure) return itemResult.Error;
        var item = itemResult.Value;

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

        await items.AddAsync(item, ct);

        if (item.QuantityOnHand > 0m)
        {
            var movement = StockMovement.Create(
                item.Id,
                StockMovementType.Adjustment,
                item.QuantityOnHand,
                item.QuantityOnHand,
                item.AvgUnitCost,
                "OpeningStock",
                item.Id,
                "Initial inventory balance",
                now,
                currentUser.UserId!.Value);

            if (movement.IsFailure) return movement.Error;
            await items.AddStockMovementAsync(movement.Value, ct);
        }

        await unitOfWork.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        logger.LogInformation("User {UserId} created item {ItemId}", currentUser.UserId, item.Id);
        return item.ToDto(tagsResult.Value.CategoryLookup, tagsResult.Value.TypeLookup);
    }
}
