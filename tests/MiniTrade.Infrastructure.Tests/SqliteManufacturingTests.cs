using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using MiniTrade.Application;
using MiniTrade.Application.Abstractions.Security;
using MiniTrade.Application.DTOs;
using MiniTrade.Application.Features.Items;
using MiniTrade.Application.Features.Manufacturing;
using MiniTrade.Domain.Entities;
using MiniTrade.Domain.Enums;
using MiniTrade.Infrastructure.Persistence;

namespace MiniTrade.Infrastructure.Tests;

public sealed class SqliteManufacturingTests : IDisposable
{
    private readonly string _tempDir;
    private readonly string _dbPath;

    public SqliteManufacturingTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "minitrade-mfg-tests", Guid.NewGuid().ToString("N"));
        _dbPath = Path.Combine(_tempDir, "minitrade.db");
        Directory.CreateDirectory(_tempDir);
    }

    [Fact]
    public async Task AssembleVaseFromLampBatteryWood_DeductsComponentsAddsVaseAndChecksShortStock()
    {
        var services = new ServiceCollection();
        services.AddLogging(b => b.SetMinimumLevel(LogLevel.Warning));
        services.AddSingleton<ICurrentUserService>(new TestUser());
        services.AddApplication();
        services.AddInfrastructure(new InfrastructureOptions(_dbPath, Path.Combine(_tempDir, "logs")));

        await using var provider = services.BuildServiceProvider();
        await DependencyInjection.InitializeDatabaseAsync(provider);

        Guid lampId, batteryId, woodId, vaseId, recipeId;

        await using (var scope = provider.CreateAsyncScope())
        {
            var createItem = scope.ServiceProvider.GetRequiredService<CreateItemHandler>();
            lampId = (await createItem.HandleAsync(new CreateItemCommand("LMP", "Lamp", "pcs", null, true, false, true, 5m, 3m, 6m, 1m), CancellationToken.None)).Value.Id;
            batteryId = (await createItem.HandleAsync(new CreateItemCommand("BAT", "Battery", "pcs", null, true, false, true, 5m, 1m, 2m, 1m), CancellationToken.None)).Value.Id;
            woodId = (await createItem.HandleAsync(new CreateItemCommand("WOD", "Wood", "pcs", null, true, false, true, 10m, 2m, 4m, 2m), CancellationToken.None)).Value.Id;
            vaseId = (await createItem.HandleAsync(new CreateItemCommand("VAS", "LED Vase", "pcs", null, false, true, true, 0m, 0m, 25m, 1m), CancellationToken.None)).Value.Id;

            var createRecipe = scope.ServiceProvider.GetRequiredService<CreateBomRecipeHandler>();
            var rec = await createRecipe.HandleAsync(
                new CreateBomRecipeCommand(
                    "Standard Vase", vaseId, 1m, 2m,
                    [new BomLineInputDto(lampId, 1m), new BomLineInputDto(batteryId, 1m), new BomLineInputDto(woodId, 2m)]),
                CancellationToken.None);
            Assert.True(rec.IsSuccess);
            recipeId = rec.Value;

            // Build 2 Vases: 2 Lamps ($6) + 2 Batteries ($2) + 4 Wood ($8) + $4 labor = $20 total ($10/vase)
            var exec = scope.ServiceProvider.GetRequiredService<ExecuteProductionOrderHandler>();
            var order = await exec.HandleAsync(
                new ExecuteProductionOrderCommand(
                    vaseId, 2m, 4m, DateTimeOffset.UtcNow, recipeId, "Batch 1",
                    [new ProductionComponentInputDto(lampId, 2m), new ProductionComponentInputDto(batteryId, 2m), new ProductionComponentInputDto(woodId, 4m)]),
                CancellationToken.None);

            Assert.True(order.IsSuccess);
            Assert.Equal("PRD-00001", order.Value.OrderNumber);
            Assert.Equal(16.00m, order.Value.ComponentsTotalCost);
            Assert.Equal(20.00m, order.Value.TotalCost);
            Assert.Equal(10.00m, order.Value.UnitCost);
        }

        await using (var scope = provider.CreateAsyncScope())
        {
            var getItem = scope.ServiceProvider.GetRequiredService<GetItemDetailHandler>();
            Assert.Equal(3m, (await getItem.HandleAsync(new GetItemDetailQuery(lampId), CancellationToken.None)).Value.QuantityOnHand);
            Assert.Equal(3m, (await getItem.HandleAsync(new GetItemDetailQuery(batteryId), CancellationToken.None)).Value.QuantityOnHand);
            Assert.Equal(6m, (await getItem.HandleAsync(new GetItemDetailQuery(woodId), CancellationToken.None)).Value.QuantityOnHand);

            var vase = (await getItem.HandleAsync(new GetItemDetailQuery(vaseId), CancellationToken.None)).Value;
            Assert.Equal(2m, vase.QuantityOnHand);
            Assert.Equal(10.00m, vase.AvgUnitCost);

            // Attempting to build 4 more vases (needs 4 lamps, only 3 available) fails cleanly
            var exec = scope.ServiceProvider.GetRequiredService<ExecuteProductionOrderHandler>();
            var shortRes = await exec.HandleAsync(
                new ExecuteProductionOrderCommand(
                    vaseId, 4m, 0m, DateTimeOffset.UtcNow, recipeId, null,
                    [new ProductionComponentInputDto(lampId, 4m)]),
                CancellationToken.None);
            Assert.True(shortRes.IsFailure);
            Assert.Equal("Inventory.InsufficientStock", shortRes.Error.Code);

            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var ledger = await db.LedgerEntries.AsNoTracking().ToListAsync();
            Assert.True(LedgerEntry.ValidateBalanced(ledger).IsSuccess);
        }
    }

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        if (Directory.Exists(_tempDir)) Directory.Delete(_tempDir, recursive: true);
    }

    private sealed class TestUser : ICurrentUserService
    {
        public Guid? UserId { get; } = Guid.NewGuid();
        public string? Username => "admin";
        public UserRole? Role => UserRole.Admin;
        public bool IsAuthenticated => true;
    }
}
