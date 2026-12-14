using MiniTrade.Application.DTOs;
using MiniTrade.Domain.Entities;

namespace MiniTrade.Application.Common;

internal static class InventoryMappers
{
    public static CatalogTagDto ToDto(this Category category) => new(
        category.Id,
        category.Name,
        category.Description,
        category.IsActive);

    public static CatalogTagDto ToDto(this ItemType itemType) => new(
        itemType.Id,
        itemType.Name,
        itemType.Description,
        itemType.IsActive);

    public static ItemSummaryDto ToDto(
        this Item item,
        IReadOnlyDictionary<Guid, CatalogTagDto>? categoryLookup = null,
        IReadOnlyDictionary<Guid, CatalogTagDto>? typeLookup = null)
    {
        var categories = item.Categories
            .Select(c =>
                c.Category?.ToDto()
                ?? (categoryLookup is not null && categoryLookup.TryGetValue(c.CategoryId, out var dto) ? dto : null))
            .Where(d => d is not null)
            .Select(d => d!)
            .OrderBy(d => d.Name)
            .ToList();

        var itemTypes = item.ItemTypes
            .Select(t =>
                t.ItemType?.ToDto()
                ?? (typeLookup is not null && typeLookup.TryGetValue(t.ItemTypeId, out var dto) ? dto : null))
            .Where(d => d is not null)
            .Select(d => d!)
            .OrderBy(d => d.Name)
            .ToList();

        return new ItemSummaryDto(
            item.Id,
            item.Sku,
            item.Name,
            item.Unit,
            item.Description,
            item.CanPurchase,
            item.CanManufacture,
            item.CanSell,
            item.QuantityOnHand,
            item.AvgUnitCost.ToDecimal(),
            item.DefaultSalePrice.ToDecimal(),
            item.ReorderLevel,
            item.IsLowStock,
            item.IsActive,
            categories,
            itemTypes);
    }

    public static StockMovementDto ToDto(this StockMovement movement) => new(
        movement.Id,
        movement.ItemId,
        movement.MovementType,
        movement.QuantityDelta,
        movement.BalanceAfter,
        movement.UnitCost.ToDecimal(),
        movement.ReferenceType,
        movement.ReferenceId,
        movement.Notes,
        movement.OccurredAtUtc);
}
