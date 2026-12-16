using Microsoft.Extensions.DependencyInjection;
using MiniTrade.App.Services;
using MiniTrade.App.ViewModels;
using MiniTrade.Application.DTOs;
using NSubstitute;

namespace MiniTrade.App.Tests;

public sealed class ManufacturingViewModelTests
{
    [Fact]
    public void ChangingOutputQuantity_WithLoadedRecipe_ScalesComponentsStockShortageAndCosts()
    {
        var scopeFactory = Substitute.For<IServiceScopeFactory>();
        var localization = Substitute.For<ILocalizationService>();
        var dialogs = Substitute.For<IDialogService>();

        var vm = new ManufacturingViewModel(scopeFactory, localization, dialogs);

        var vaseId = Guid.NewGuid();
        var lampId = Guid.NewGuid();
        var woodId = Guid.NewGuid();

        vm.ManufacturableItems.Add(new ItemSummaryDto(vaseId, "VAS-1", "Vase", "pcs", null, false, true, true, 0m, 0m, 60m, 1m, true, true, [], []));
        vm.AllActiveItems.Add(new ItemSummaryDto(lampId, "LMP-1", "LED Lamp", "pcs", null, true, false, true, 4m, 10m, 15m, 1m, false, true, [], []));
        vm.AllActiveItems.Add(new ItemSummaryDto(woodId, "WOD-1", "Wood Base", "pcs", null, true, false, false, 10m, 5m, 0m, 1m, false, true, [], []));

        var recipe = new BomRecipeDto(
            Guid.NewGuid(),
            "Vase Recipe",
            vaseId,
            "VAS-1",
            "Vase",
            "pcs",
            DefaultOutputQuantity: 1m,
            DefaultLaborCost: 7m,
            IsActive: true,
            Lines:
            [
                new BomLineDto(Guid.NewGuid(), lampId, "LMP-1", "LED Lamp", "pcs", 1m, 4m, 10m),
                new BomLineDto(Guid.NewGuid(), woodId, "WOD-1", "Wood Base", "pcs", 2m, 10m, 5m)
            ]);

        // Load recipe for 1 unit -> components = $20, labor = $7, total = $27, unit = $27, stock sufficient
        vm.SelectedRecipeForBuild = recipe;
        Assert.Equal(20m, vm.ComponentsCost);
        Assert.Equal(27m, vm.TotalBatchCost);
        Assert.Equal(27m, vm.ProjectedUnitCost);
        Assert.All(vm.BuildComponents, c => Assert.False(c.IsShort));
        Assert.False(vm.HasShortStock);
        Assert.True(vm.CanExecuteBuild);
        Assert.Null(vm.ComponentsError);

        // Change Output Quantity to 5 -> Lamp needs 5 (only 4 available -> IsShort!), build must be blocked in UI
        vm.OutputQuantityText = "5";

        var lampRow = vm.BuildComponents.Single(c => c.ComponentItemId == lampId);
        var woodRow = vm.BuildComponents.Single(c => c.ComponentItemId == woodId);
        Assert.Equal(5m, lampRow.QuantityUsed);
        Assert.Equal(50m, lampRow.LineCost);
        Assert.True(lampRow.IsShort);
        Assert.True(vm.HasShortStock);
        Assert.False(vm.CanExecuteBuild);
        Assert.False(string.IsNullOrWhiteSpace(vm.ComponentsError));

        Assert.Equal(10m, woodRow.QuantityUsed);
        Assert.Equal(50m, woodRow.LineCost);
        Assert.False(woodRow.IsShort);

        Assert.Equal("35.00", vm.LaborCostText);
        Assert.Equal(100m, vm.ComponentsCost);
        Assert.Equal(135m, vm.TotalBatchCost);
        Assert.Equal(27m, vm.ProjectedUnitCost);
    }
}
