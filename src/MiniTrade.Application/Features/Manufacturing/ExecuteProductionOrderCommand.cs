using System.Diagnostics;
using FluentValidation;
using Microsoft.Extensions.Logging;
using MiniTrade.Application.Abstractions.Diagnostics;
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

namespace MiniTrade.Application.Features.Manufacturing;

public sealed record ExecuteProductionOrderCommand(
    Guid OutputItemId,
    decimal OutputQuantity,
    decimal LaborOrOverheadCost,
    DateTimeOffset ProducedAtUtc,
    Guid? BomRecipeId,
    string? Notes,
    IReadOnlyList<ProductionComponentInputDto> Components);

public sealed class ExecuteProductionOrderHandler(
    IProductionRepository production,
    IItemRepository items,
    ILedgerRepository ledger,
    IUnitOfWork unitOfWork,
    ICurrentUserService currentUser,
    IDateTimeProvider clock,
    IAppMetrics metrics,
    IValidator<ExecuteProductionOrderCommand> validator,
    ILogger<ExecuteProductionOrderHandler> logger)
{
    public async Task<Result<ProductionOrderDto>> HandleAsync(ExecuteProductionOrderCommand command, CancellationToken ct)
    {
        var sw = Stopwatch.StartNew();
        var auth = AuthGuard.EnsureAuthenticated(currentUser);
        if (auth.IsFailure) return auth.Error;

        var validation = await validator.ValidateToResultAsync(command, ct);
        if (validation.IsFailure) return validation.Error;

        var outputItem = await items.GetByIdAsync(command.OutputItemId, ct);
        if (outputItem is null) return Error.NotFound("Inventory.ItemNotFound", "Output item was not found.");
        if (!outputItem.IsActive || !outputItem.CanManufacture)
        {
            return Error.Validation("Assembly.OutputNotManufacturable", "Selected output item must be active and marked as manufacturable.");
        }

        // Merge duplicate component lines before stock verification
        var mergedComponents = command.Components
            .GroupBy(c => c.ComponentItemId)
            .Select(g => (ComponentId: g.Key, QtyUsed: g.Sum(x => x.QuantityUsed)))
            .ToList();

        var loadedComponents = new Dictionary<Guid, Item>();
        var shortComponents = new List<string>();

        foreach (var (compId, qtyUsed) in mergedComponents)
        {
            if (compId == outputItem.Id)
            {
                return Error.Validation("Assembly.SelfConsumptionNotAllowed", "An item cannot consume itself as a component.");
            }

            if (qtyUsed <= 0m)
            {
                return Error.Validation("Assembly.InvalidComponentQty", "Component quantity must be greater than zero.");
            }

            var comp = await items.GetByIdAsync(compId, ct);
            if (comp is null || !comp.IsActive)
            {
                return Error.NotFound("Inventory.ItemNotFound", "One or more component items were not found or are inactive.");
            }

            if (comp.QuantityOnHand < qtyUsed)
            {
                shortComponents.Add($"{comp.Name} ({comp.QuantityOnHand}/{qtyUsed})");
            }

            loadedComponents[compId] = comp;
        }

        if (shortComponents.Count > 0)
        {
            logger.LogWarning(
                "Insufficient stock for production of {OutputItemId}: {ShortCount} short component(s)",
                outputItem.Id,
                shortComponents.Count);

            return Error.Validation(
                "Inventory.InsufficientStock",
                $"Insufficient component stock: {string.Join(", ", shortComponents)}.");
        }

        var userId = currentUser.UserId!.Value;
        var now = clock.UtcNow;

        await using var tx = await unitOfWork.BeginTransactionAsync(ct);

        var orderNumber = await production.GetNextOrderNumberAsync(ct);
        var drafts = mergedComponents
            .Select(c => new ConsumptionDraft(c.ComponentId, c.QtyUsed, loadedComponents[c.ComponentId].AvgUnitCost))
            .ToList();

        var orderResult = ProductionOrder.Create(
            orderNumber,
            command.BomRecipeId,
            outputItem.Id,
            command.OutputQuantity,
            Money.FromDecimal(command.LaborOrOverheadCost),
            command.ProducedAtUtc,
            command.Notes,
            userId,
            now,
            drafts);

        if (orderResult.IsFailure) return orderResult.Error;
        var order = orderResult.Value;

        foreach (var consumption in order.Consumptions)
        {
            var comp = loadedComponents[consumption.ComponentItemId];
            var deduct = comp.ConsumeStock(consumption.QuantityUsed);
            if (deduct.IsFailure) return deduct.Error;

            var outMove = StockMovement.Create(
                comp.Id,
                StockMovementType.AssemblyConsumption,
                -consumption.QuantityUsed,
                comp.QuantityOnHand,
                consumption.UnitCostAtConsumption,
                "ProductionOrder",
                order.Id,
                order.OrderNumber,
                order.ProducedAtUtc,
                userId);

            if (outMove.IsFailure) return outMove.Error;
            await items.AddStockMovementAsync(outMove.Value, ct);
        }

        var addFinished = outputItem.AddManufacturedStock(order.OutputQuantity, order.TotalCost);
        if (addFinished.IsFailure) return addFinished.Error;

        var inMove = StockMovement.Create(
            outputItem.Id,
            StockMovementType.AssemblyOutput,
            order.OutputQuantity,
            outputItem.QuantityOnHand,
            order.UnitCost,
            "ProductionOrder",
            order.Id,
            order.OrderNumber,
            order.ProducedAtUtc,
            userId);

        if (inMove.IsFailure) return inMove.Error;
        await items.AddStockMovementAsync(inMove.Value, ct);

        var ledgerEntries = BuildLedgerEntries(order, outputItem.Name, userId);
        var balance = LedgerEntry.ValidateBalanced(ledgerEntries);
        if (balance.IsFailure) return balance.Error;

        await production.AddOrderAsync(order, ct);
        await ledger.AddRangeAsync(ledgerEntries, ct);
        await unitOfWork.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        sw.Stop();
        metrics.RecordTransactionPosted("assembly", sw.Elapsed.TotalMilliseconds);
        logger.LogInformation(
            "Executed production order {OrderNumber} producing {OutputQty} of {OutputItemId}",
            order.OrderNumber,
            order.OutputQuantity,
            outputItem.Id);

        var consumptionDtos = order.Consumptions.Select(c =>
        {
            var comp = loadedComponents[c.ComponentItemId];
            return new ProductionConsumptionDto(
                c.Id, c.ComponentItemId, comp.Sku, comp.Name, comp.Unit,
                c.QuantityUsed, c.UnitCostAtConsumption.ToDecimal(), c.LineTotalCost.ToDecimal());
        }).ToList();

        return new ProductionOrderDto(
            order.Id,
            order.OrderNumber,
            order.BomRecipeId,
            outputItem.Id,
            outputItem.Sku,
            outputItem.Name,
            outputItem.Unit,
            order.OutputQuantity,
            order.ComponentsTotalCost.ToDecimal(),
            order.LaborOrOverheadCost.ToDecimal(),
            order.TotalCost.ToDecimal(),
            order.UnitCost.ToDecimal(),
            order.ProducedAtUtc,
            order.Notes,
            consumptionDtos);
    }

    private static List<LedgerEntry> BuildLedgerEntries(ProductionOrder order, string outputName, Guid userId)
    {
        var groupId = Guid.NewGuid();
        var desc = $"Assembly {order.OrderNumber}: {order.OutputQuantity} x {outputName}";
        var entries = new List<LedgerEntry>();

        if (order.TotalCost.IsPositive)
        {
            entries.Add(LedgerEntry.Debit(
                groupId, order.ProducedAtUtc, LedgerEntryType.Assembly,
                "ProductionOrder", order.Id, LedgerAccount.Inventory, order.TotalCost, desc, userId));
        }

        if (order.ComponentsTotalCost.IsPositive)
        {
            entries.Add(LedgerEntry.Credit(
                groupId, order.ProducedAtUtc, LedgerEntryType.Assembly,
                "ProductionOrder", order.Id, LedgerAccount.Inventory, order.ComponentsTotalCost, desc, userId));
        }

        if (order.LaborOrOverheadCost.IsPositive)
        {
            entries.Add(LedgerEntry.Credit(
                groupId, order.ProducedAtUtc, LedgerEntryType.Assembly,
                "ProductionOrder", order.Id, LedgerAccount.ManufacturingOffset, order.LaborOrOverheadCost, desc, userId));
        }

        return entries;
    }
}
