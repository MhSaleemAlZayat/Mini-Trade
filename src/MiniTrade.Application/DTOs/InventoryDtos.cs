using MiniTrade.Domain.Enums;

namespace MiniTrade.Application.DTOs;

public sealed record CatalogTagDto(
    Guid Id,
    string Name,
    string? Description,
    bool IsActive);

public sealed record ItemSummaryDto(
    Guid Id,
    string Sku,
    string Name,
    string Unit,
    string? Description,
    bool CanPurchase,
    bool CanManufacture,
    bool CanSell,
    decimal QuantityOnHand,
    decimal AvgUnitCost,
    decimal DefaultSalePrice,
    decimal ReorderLevel,
    bool IsLowStock,
    bool IsActive,
    IReadOnlyList<CatalogTagDto> Categories,
    IReadOnlyList<CatalogTagDto> ItemTypes);

public sealed record StockMovementDto(
    Guid Id,
    Guid ItemId,
    StockMovementType MovementType,
    decimal QuantityDelta,
    decimal BalanceAfter,
    decimal UnitCost,
    string ReferenceType,
    Guid? ReferenceId,
    string? Notes,
    DateTimeOffset OccurredAtUtc);

public sealed record ItemFilter(
    string? Search = null,
    bool LowStockOnly = false,
    bool? CanPurchase = null,
    bool? CanManufacture = null,
    bool? CanSell = null,
    IReadOnlyList<Guid>? CategoryIds = null,
    IReadOnlyList<Guid>? ItemTypeIds = null,
    bool IncludeInactive = false);
