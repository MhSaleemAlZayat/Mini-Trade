using MiniTrade.Domain.Entities;
using MiniTrade.Domain.ValueObjects;

namespace MiniTrade.Domain.Tests;

public sealed class InventoryTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 14, 4, 0, 0, TimeSpan.Zero);

    [Fact]
    public void ItemCreate_WithNoCapabilities_ReturnsFailure()
    {
        var sku = Sku.Create("LMP-01").Value;
        var result = Item.Create(
            sku, "Lamp", "pcs", null,
            canPurchase: false, canManufacture: false, canSell: false,
            0m, Money.Zero, Money.FromDecimal(5m), 2m, Now);

        Assert.True(result.IsFailure);
        Assert.Equal("Inventory.CapabilityRequired", result.Error.Code);
    }

    [Fact]
    public void ItemApplyPurchase_UpdatesWeightedAverageUnitCost()
    {
        var item = Item.Create(
            Sku.Create("LMP-01").Value, "Lamp", "pcs", null,
            true, false, true,
            10m, Money.FromDecimal(2m), Money.FromDecimal(6m), 3m, Now).Value;

        var purchase = item.ApplyPurchase(10m, Money.FromDecimal(4m));

        Assert.True(purchase.IsSuccess);
        Assert.Equal(20m, item.QuantityOnHand);
        Assert.Equal(3.00m, item.AvgUnitCost.ToDecimal());
    }

    [Fact]
    public void ItemConsumeStock_WhenInsufficient_ReturnsFailureAndKeepsBalance()
    {
        var item = Item.Create(
            Sku.Create("BAT-01").Value, "Battery", "pcs", null,
            true, false, true,
            3m, Money.FromDecimal(1m), Money.FromDecimal(2.5m), 2m, Now).Value;

        var result = item.ConsumeStock(5m);

        Assert.True(result.IsFailure);
        Assert.Equal("Inventory.InsufficientStock", result.Error.Code);
        Assert.Equal(3m, item.QuantityOnHand);
    }

    [Fact]
    public void ItemTagAssignments_SupportMultipleCategoriesAndTypesWithoutDuplicates()
    {
        var item = Item.Create(
            Sku.Create("VAS-01").Value, "LED Wood Vase", "pcs", null,
            false, true, true,
            0m, Money.Zero, Money.FromDecimal(25m), 2m, Now).Value;

        var cat1 = Guid.NewGuid();
        var cat2 = Guid.NewGuid();
        var type1 = Guid.NewGuid();
        var type2 = Guid.NewGuid();

        item.SetCategories([cat1, cat2, cat1]);
        item.SetItemTypes([type1, type2, type2]);

        Assert.Equal(2, item.Categories.Count);
        Assert.Equal(2, item.ItemTypes.Count);
    }
}
