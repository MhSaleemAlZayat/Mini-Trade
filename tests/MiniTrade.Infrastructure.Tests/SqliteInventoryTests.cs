using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using MiniTrade.Application;
using MiniTrade.Application.Abstractions.Security;
using MiniTrade.Application.DTOs;
using MiniTrade.Application.Features.Items;
using MiniTrade.Domain.Enums;

namespace MiniTrade.Infrastructure.Tests;

public sealed class SqliteInventoryTests : IDisposable
{
    private readonly string _tempDir;
    private readonly string _dbPath;
    private readonly string _logsDir;

    public SqliteInventoryTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "minitrade-inv-tests", Guid.NewGuid().ToString("N"));
        _dbPath = Path.Combine(_tempDir, "minitrade.db");
        _logsDir = Path.Combine(_tempDir, "logs");
        Directory.CreateDirectory(_tempDir);
    }

    [Fact]
    public async Task InventoryCrudAndMultiTagFiltering_PersistsAndQueriesAccuratelyInSqlite()
    {
        var session = new TestCurrentUser { IsAuthenticated = true, UserId = Guid.NewGuid(), Role = UserRole.Admin };
        await using var provider = BuildProvider(session);
        await DependencyInjection.InitializeDatabaseAsync(provider);

        Guid lampId;
        Guid lightingId;
        Guid decorId;
        Guid electricTypeId;

        await using (var scope = provider.CreateAsyncScope())
        {
            var createCat = scope.ServiceProvider.GetRequiredService<CreateCategoryHandler>();
            var lighting = await createCat.HandleAsync(new CreateCategoryCommand("Lighting"), CancellationToken.None);
            var decor = await createCat.HandleAsync(new CreateCategoryCommand("Home Decor"), CancellationToken.None);
            Assert.True(lighting.IsSuccess);
            Assert.True(decor.IsSuccess);
            lightingId = lighting.Value.Id;
            decorId = decor.Value.Id;

            var createItem = scope.ServiceProvider.GetRequiredService<CreateItemHandler>();
            var lamp = await createItem.HandleAsync(
                new CreateItemCommand(
                    "LMP-01", "LED Lamp", "pcs", null,
                    CanPurchase: true, CanManufacture: false, CanSell: true,
                    InitialQuantity: 2m, InitialUnitCost: 3.50m, DefaultSalePrice: 7.25m, ReorderLevel: 5m,
                    CategoryIds: [lightingId],
                    NewCategoryNames: ["Spare Parts"],
                    ItemTypeIds: null,
                    NewItemTypeNames: ["Electrical", "Fragile"]),
                CancellationToken.None);

            Assert.True(lamp.IsSuccess);
            lampId = lamp.Value.Id;
            Assert.True(lamp.Value.IsLowStock);
            Assert.Equal(2, lamp.Value.Categories.Count);
            Assert.Equal(2, lamp.Value.ItemTypes.Count);
            electricTypeId = lamp.Value.ItemTypes.First(t => t.Name == "Electrical").Id;

            var vase = await createItem.HandleAsync(
                new CreateItemCommand(
                    "VAS-01", "فازة خشبية", "pcs", null,
                    CanPurchase: false, CanManufacture: true, CanSell: true,
                    InitialQuantity: 10m, InitialUnitCost: 12.00m, DefaultSalePrice: 25.00m, ReorderLevel: 2m,
                    CategoryIds: [decorId],
                    NewCategoryNames: null,
                    ItemTypeIds: null,
                    NewItemTypeNames: ["Handmade"]),
                CancellationToken.None);
            Assert.True(vase.IsSuccess);
        }

        await using (var scope = provider.CreateAsyncScope())
        {
            var listItems = scope.ServiceProvider.GetRequiredService<ListItemsHandler>();

            // Filter by Category + Type
            var byElectric = await listItems.HandleAsync(
                new ListItemsQuery(new ItemFilter(CategoryIds: [lightingId], ItemTypeIds: [electricTypeId])),
                CancellationToken.None);
            Assert.True(byElectric.IsSuccess);
            Assert.Single(byElectric.Value);
            Assert.Equal("LMP-01", byElectric.Value[0].Sku);

            // Filter LowStockOnly (numeric decimal comparison: 2 <= 5 vs 10 <= 2)
            var lowStock = await listItems.HandleAsync(
                new ListItemsQuery(new ItemFilter(LowStockOnly: true)),
                CancellationToken.None);
            Assert.Single(lowStock.Value);
            Assert.Equal(lampId, lowStock.Value[0].Id);

            // Arabic search
            var arabicSearch = await listItems.HandleAsync(
                new ListItemsQuery(new ItemFilter(Search: "فازة")),
                CancellationToken.None);
            Assert.Single(arabicSearch.Value);

            // Update item: replace categories and add a new type on the fly
            var updateItem = scope.ServiceProvider.GetRequiredService<UpdateItemHandler>();
            var updated = await updateItem.HandleAsync(
                new UpdateItemCommand(
                    lampId, "LMP-01", "LED Lamp Pro", "pcs", "Updated",
                    true, false, true, 8.00m, 5m,
                    CategoryIds: [decorId],
                    NewCategoryNames: null,
                    ItemTypeIds: [electricTypeId],
                    NewItemTypeNames: ["Portable"]),
                CancellationToken.None);
            Assert.True(updated.IsSuccess);
            Assert.Single(updated.Value.Categories);
            Assert.Equal("Home Decor", updated.Value.Categories[0].Name);
            Assert.Equal(2, updated.Value.ItemTypes.Count);

            // Delete assigned category fails, unassigned category succeeds
            var deleteCat = scope.ServiceProvider.GetRequiredService<DeleteCategoryHandler>();
            var delAssigned = await deleteCat.HandleAsync(new DeleteCategoryCommand(decorId), CancellationToken.None);
            Assert.True(delAssigned.IsFailure);
            Assert.Equal("Catalog.TagInUse", delAssigned.Error.Code);

            var delUnassigned = await deleteCat.HandleAsync(new DeleteCategoryCommand(lightingId), CancellationToken.None);
            Assert.True(delUnassigned.IsSuccess);

            // Stock movements sorted natively in SQLite
            var movements = await scope.ServiceProvider.GetRequiredService<GetItemStockMovementsHandler>()
                .HandleAsync(new GetItemStockMovementsQuery(lampId), CancellationToken.None);
            Assert.True(movements.IsSuccess);
            Assert.Single(movements.Value);
            Assert.Equal(2m, movements.Value[0].QuantityDelta);
            Assert.Equal(3.50m, movements.Value[0].UnitCost);
        }
    }

    private ServiceProvider BuildProvider(ICurrentUserService currentUser)
    {
        var services = new ServiceCollection();
        services.AddLogging(b => b.SetMinimumLevel(LogLevel.Warning));
        services.AddSingleton(currentUser);
        services.AddApplication();
        services.AddInfrastructure(new InfrastructureOptions(_dbPath, _logsDir));
        return services.BuildServiceProvider();
    }

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        if (Directory.Exists(_tempDir))
        {
            Directory.Delete(_tempDir, recursive: true);
        }
    }

    private sealed class TestCurrentUser : ICurrentUserService
    {
        public Guid? UserId { get; set; }
        public string? Username { get; set; }
        public UserRole? Role { get; set; }
        public bool IsAuthenticated { get; set; }
    }
}
