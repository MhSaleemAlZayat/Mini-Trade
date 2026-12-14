using MiniTrade.Domain.Common;
using MiniTrade.Domain.ValueObjects;

namespace MiniTrade.Domain.Entities;

/// <summary>
/// Unified inventory item that can be purchased raw, manufactured/assembled, and/or sold.
/// </summary>
public sealed class Item : Entity<Guid>
{
    private readonly List<ItemCategory> _categories = [];
    private readonly List<ItemTypeAssignment> _itemTypes = [];

    private Item()
    {
    }

    private Item(
        Guid id,
        string sku,
        string normalizedSku,
        string name,
        string unit,
        string? description,
        bool canPurchase,
        bool canManufacture,
        bool canSell,
        decimal quantityOnHand,
        Money avgUnitCost,
        Money defaultSalePrice,
        decimal reorderLevel,
        bool isActive,
        DateTimeOffset createdAtUtc) : base(id)
    {
        Sku = sku;
        NormalizedSku = normalizedSku;
        Name = name;
        Unit = unit;
        Description = description;
        CanPurchase = canPurchase;
        CanManufacture = canManufacture;
        CanSell = canSell;
        QuantityOnHand = quantityOnHand;
        AvgUnitCost = avgUnitCost;
        DefaultSalePrice = defaultSalePrice;
        ReorderLevel = reorderLevel;
        IsActive = isActive;
        CreatedAtUtc = createdAtUtc;
    }

    public string Sku { get; private set; } = string.Empty;
    public string NormalizedSku { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public string Unit { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public bool CanPurchase { get; private set; }
    public bool CanManufacture { get; private set; }
    public bool CanSell { get; private set; }
    public decimal QuantityOnHand { get; private set; }
    public Money AvgUnitCost { get; private set; }
    public Money DefaultSalePrice { get; private set; }
    public decimal ReorderLevel { get; private set; }
    public bool IsActive { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }

    public IReadOnlyCollection<ItemCategory> Categories => _categories.AsReadOnly();
    public IReadOnlyCollection<ItemTypeAssignment> ItemTypes => _itemTypes.AsReadOnly();

    public bool IsLowStock => IsActive && QuantityOnHand <= ReorderLevel;

    public static Result<Item> Create(
        Sku sku,
        string name,
        string unit,
        string? description,
        bool canPurchase,
        bool canManufacture,
        bool canSell,
        decimal initialQuantity,
        Money initialUnitCost,
        Money defaultSalePrice,
        decimal reorderLevel,
        DateTimeOffset createdAtUtc)
    {
        var validation = ValidateCoreFields(
            name, unit, canPurchase, canManufacture, canSell,
            initialQuantity, initialUnitCost, defaultSalePrice, reorderLevel);

        if (validation.IsFailure)
        {
            return validation.Error;
        }

        return new Item(
            Guid.NewGuid(),
            sku.Value,
            sku.Normalized,
            name.Trim(),
            unit.Trim(),
            string.IsNullOrWhiteSpace(description) ? null : description.Trim(),
            canPurchase,
            canManufacture,
            canSell,
            Math.Round(initialQuantity, 4, MidpointRounding.AwayFromZero),
            initialUnitCost,
            defaultSalePrice,
            Math.Round(reorderLevel, 4, MidpointRounding.AwayFromZero),
            isActive: true,
            createdAtUtc);
    }

    public Result UpdateDetails(
        Sku sku,
        string name,
        string unit,
        string? description,
        bool canPurchase,
        bool canManufacture,
        bool canSell,
        Money defaultSalePrice,
        decimal reorderLevel)
    {
        var validation = ValidateCoreFields(
            name, unit, canPurchase, canManufacture, canSell,
            QuantityOnHand, AvgUnitCost, defaultSalePrice, reorderLevel);

        if (validation.IsFailure)
        {
            return validation;
        }

        Sku = sku.Value;
        NormalizedSku = sku.Normalized;
        Name = name.Trim();
        Unit = unit.Trim();
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        CanPurchase = canPurchase;
        CanManufacture = canManufacture;
        CanSell = canSell;
        DefaultSalePrice = defaultSalePrice;
        ReorderLevel = Math.Round(reorderLevel, 4, MidpointRounding.AwayFromZero);

        return Result.Success();
    }

    public void SetCategories(IEnumerable<Guid> categoryIds)
    {
        _categories.Clear();
        foreach (var categoryId in categoryIds.Distinct())
        {
            _categories.Add(new ItemCategory(Id, categoryId));
        }
    }

    public void SetItemTypes(IEnumerable<Guid> itemTypeIds)
    {
        _itemTypes.Clear();
        foreach (var itemTypeId in itemTypeIds.Distinct())
        {
            _itemTypes.Add(new ItemTypeAssignment(Id, itemTypeId));
        }
    }

    public Result ApplyPurchase(decimal quantity, Money netUnitCost)
    {
        if (quantity <= 0m || netUnitCost.IsNegative)
        {
            return Error.Validation("Inventory.InvalidPurchaseLine", "Purchased quantity must be > 0 and unit cost >= 0.");
        }

        var existingValue = AvgUnitCost.ToDecimal() * QuantityOnHand;
        var addedValue = netUnitCost.ToDecimal() * quantity;
        var newQty = QuantityOnHand + quantity;

        AvgUnitCost = Money.FromDecimal((existingValue + addedValue) / newQty);
        QuantityOnHand = Math.Round(newQty, 4, MidpointRounding.AwayFromZero);
        return Result.Success();
    }

    public Result AddManufacturedStock(decimal outputQuantity, Money totalBatchCost)
    {
        if (outputQuantity <= 0m || totalBatchCost.IsNegative)
        {
            return Error.Validation("Assembly.InvalidOutput", "Output quantity must be > 0 and batch cost >= 0.");
        }

        var existingValue = AvgUnitCost.ToDecimal() * QuantityOnHand;
        var newQty = QuantityOnHand + outputQuantity;

        AvgUnitCost = Money.FromDecimal((existingValue + totalBatchCost.ToDecimal()) / newQty);
        QuantityOnHand = Math.Round(newQty, 4, MidpointRounding.AwayFromZero);
        return Result.Success();
    }

    public Result ConsumeStock(decimal quantity)
    {
        if (quantity <= 0m)
        {
            return Error.Validation("Inventory.InvalidQuantity", "Quantity must be greater than zero.");
        }

        if (QuantityOnHand < quantity)
        {
            return Error.Validation(
                "Inventory.InsufficientStock",
                $"Insufficient stock for item '{Name}'. Available: {QuantityOnHand}, requested: {quantity}.");
        }

        QuantityOnHand = Math.Round(QuantityOnHand - quantity, 4, MidpointRounding.AwayFromZero);
        return Result.Success();
    }

    public void SetActive(bool isActive) => IsActive = isActive;

    private static Result ValidateCoreFields(
        string name,
        string unit,
        bool canPurchase,
        bool canManufacture,
        bool canSell,
        decimal quantity,
        Money unitCost,
        Money salePrice,
        decimal reorderLevel)
    {
        var trimmedName = name.Trim();
        if (string.IsNullOrWhiteSpace(trimmedName) || trimmedName.Length > 120)
        {
            return Error.Validation("Inventory.NameInvalid", "Item name must be between 1 and 120 characters.");
        }

        var trimmedUnit = unit.Trim();
        if (string.IsNullOrWhiteSpace(trimmedUnit) || trimmedUnit.Length > 20)
        {
            return Error.Validation("Inventory.UnitInvalid", "Unit must be between 1 and 20 characters.");
        }

        if (!canPurchase && !canManufacture && !canSell)
        {
            return Error.Validation("Inventory.CapabilityRequired", "Item must allow at least one capability (Purchase, Manufacture, or Sell).");
        }

        if (quantity < 0m || unitCost.IsNegative || salePrice.IsNegative || reorderLevel < 0m)
        {
            return Error.Validation("Inventory.NegativeValuesNotAllowed", "Stock quantity, costs, prices, and reorder level cannot be negative.");
        }

        return Result.Success();
    }
}
