using MiniTrade.Domain.Common;
using MiniTrade.Domain.Enums;
using MiniTrade.Domain.ValueObjects;

namespace MiniTrade.Domain.Entities;

/// <summary>
/// Immutable stock audit record tracking every quantity change on an Item.
/// </summary>
public sealed class StockMovement : Entity<Guid>
{
    private StockMovement()
    {
    }

    private StockMovement(
        Guid id,
        Guid itemId,
        StockMovementType movementType,
        decimal quantityDelta,
        decimal balanceAfter,
        Money unitCost,
        string referenceType,
        Guid? referenceId,
        string? notes,
        DateTimeOffset occurredAtUtc,
        Guid createdByUserId) : base(id)
    {
        ItemId = itemId;
        MovementType = movementType;
        QuantityDelta = quantityDelta;
        BalanceAfter = balanceAfter;
        UnitCost = unitCost;
        ReferenceType = referenceType;
        ReferenceId = referenceId;
        Notes = notes;
        OccurredAtUtc = occurredAtUtc;
        CreatedByUserId = createdByUserId;
    }

    public Guid ItemId { get; private set; }
    public StockMovementType MovementType { get; private set; }
    public decimal QuantityDelta { get; private set; }
    public decimal BalanceAfter { get; private set; }
    public Money UnitCost { get; private set; }
    public string ReferenceType { get; private set; } = string.Empty;
    public Guid? ReferenceId { get; private set; }
    public string? Notes { get; private set; }
    public DateTimeOffset OccurredAtUtc { get; private set; }
    public Guid CreatedByUserId { get; private set; }

    public static Result<StockMovement> Create(
        Guid itemId,
        StockMovementType movementType,
        decimal quantityDelta,
        decimal balanceAfter,
        Money unitCost,
        string referenceType,
        Guid? referenceId,
        string? notes,
        DateTimeOffset occurredAtUtc,
        Guid createdByUserId)
    {
        if (balanceAfter < 0m)
        {
            return Error.Validation("Inventory.NegativeStock", "Stock balance after movement cannot be negative.");
        }

        if (string.IsNullOrWhiteSpace(referenceType))
        {
            return Error.Validation("Inventory.ReferenceRequired", "Movement reference type is required.");
        }

        return new StockMovement(
            Guid.NewGuid(),
            itemId,
            movementType,
            Math.Round(quantityDelta, 4, MidpointRounding.AwayFromZero),
            Math.Round(balanceAfter, 4, MidpointRounding.AwayFromZero),
            unitCost,
            referenceType.Trim(),
            referenceId,
            string.IsNullOrWhiteSpace(notes) ? null : notes.Trim(),
            occurredAtUtc,
            createdByUserId);
    }
}
