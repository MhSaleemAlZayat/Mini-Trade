using MiniTrade.Domain.Entities;
using MiniTrade.Domain.ValueObjects;

namespace MiniTrade.Domain.Tests;

public sealed class ManufacturingTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 14, 7, 0, 0, TimeSpan.Zero);

    [Fact]
    public void BomRecipe_SelfConsumption_ReturnsValidationFailure()
    {
        var vaseId = Guid.NewGuid();
        var result = BomRecipe.Create(
            "Invalid Vase", vaseId, 1m, Money.Zero, Now,
            [new BomLineDraft(vaseId, 1m)]);

        Assert.True(result.IsFailure);
        Assert.Equal("Assembly.SelfConsumptionNotAllowed", result.Error.Code);
    }

    [Fact]
    public void ProductionOrderCreate_ComputesFinishedUnitCostIncludingLabor()
    {
        var vaseId = Guid.NewGuid();
        var lampId = Guid.NewGuid();
        var batteryId = Guid.NewGuid();
        var woodId = Guid.NewGuid();

        // 2 Vases = 2 Lamps @ $3 + 2 Batteries @ $1 + 4 Wood @ $2 + $4 labor = $20 total -> $10/vase
        var result = ProductionOrder.Create(
            "PRD-00001", null, vaseId, 2m, Money.FromDecimal(4m), Now, "Batch 1", Guid.NewGuid(), Now,
            [
                new ConsumptionDraft(lampId, 2m, Money.FromDecimal(3m)),
                new ConsumptionDraft(batteryId, 2m, Money.FromDecimal(1m)),
                new ConsumptionDraft(woodId, 4m, Money.FromDecimal(2m))
            ]);

        Assert.True(result.IsSuccess);
        Assert.Equal(16.00m, result.Value.ComponentsTotalCost.ToDecimal());
        Assert.Equal(4.00m, result.Value.LaborOrOverheadCost.ToDecimal());
        Assert.Equal(20.00m, result.Value.TotalCost.ToDecimal());
        Assert.Equal(10.00m, result.Value.UnitCost.ToDecimal());
    }
}
