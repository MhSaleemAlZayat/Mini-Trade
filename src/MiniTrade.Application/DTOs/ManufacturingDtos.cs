namespace MiniTrade.Application.DTOs;

public sealed record BomLineInputDto(Guid ComponentItemId, decimal QuantityRequired);

public sealed record BomLineDto(
    Guid Id,
    Guid ComponentItemId,
    string ComponentSku,
    string ComponentName,
    string Unit,
    decimal QuantityRequired,
    decimal CurrentStock,
    decimal AvgUnitCost);

public sealed record BomRecipeDto(
    Guid Id,
    string Name,
    Guid OutputItemId,
    string OutputItemSku,
    string OutputItemName,
    string OutputUnit,
    decimal DefaultOutputQuantity,
    decimal DefaultLaborCost,
    bool IsActive,
    IReadOnlyList<BomLineDto> Lines);

public sealed record ProductionComponentInputDto(Guid ComponentItemId, decimal QuantityUsed);

public sealed record ProductionConsumptionDto(
    Guid Id,
    Guid ComponentItemId,
    string ComponentSku,
    string ComponentName,
    string Unit,
    decimal QuantityUsed,
    decimal UnitCostAtConsumption,
    decimal LineTotalCost);

public sealed record ProductionOrderDto(
    Guid Id,
    string OrderNumber,
    Guid? BomRecipeId,
    Guid OutputItemId,
    string OutputItemSku,
    string OutputItemName,
    string OutputUnit,
    decimal OutputQuantity,
    decimal ComponentsTotalCost,
    decimal LaborOrOverheadCost,
    decimal TotalCost,
    decimal UnitCost,
    DateTimeOffset ProducedAtUtc,
    string? Notes,
    IReadOnlyList<ProductionConsumptionDto> Consumptions);
