using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using MiniTrade.Application;
using MiniTrade.Application.Abstractions.Security;
using MiniTrade.Application.DTOs;
using MiniTrade.Application.Features.Auth;
using MiniTrade.Application.Features.Contacts;
using MiniTrade.Application.Features.Items;
using MiniTrade.Application.Features.Purchases;
using MiniTrade.Application.Features.Settings;
using MiniTrade.Domain.Entities;
using MiniTrade.Domain.Enums;
using MiniTrade.Infrastructure.Persistence;

namespace MiniTrade.Infrastructure.Tests;

public sealed class SqlitePurchaseTests : IDisposable
{
    private readonly string _tempDir;
    private readonly string _dbPath;

    public SqlitePurchaseTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "minitrade-purchase-tests", Guid.NewGuid().ToString("N"));
        _dbPath = Path.Combine(_tempDir, "minitrade.db");
        Directory.CreateDirectory(_tempDir);
    }

    [Fact]
    public async Task PostPurchase_UpdatesStockPayablesStatementLedgerAndBlocksStoreDeletion()
    {
        var services = new ServiceCollection();
        services.AddLogging(b => b.SetMinimumLevel(LogLevel.Warning));
        services.AddSingleton<ICurrentUserService>(new TestUser());
        services.AddApplication();
        services.AddInfrastructure(new InfrastructureOptions(_dbPath, Path.Combine(_tempDir, "logs")));

        await using var provider = services.BuildServiceProvider();
        await DependencyInjection.InitializeDatabaseAsync(provider);

        Guid storeId;
        Guid lampId;

        await using (var scope = provider.CreateAsyncScope())
        {
            await scope.ServiceProvider.GetRequiredService<CreateInitialAdminHandler>().HandleAsync(
                new CreateInitialAdminCommand("admin", "StrongPass1", "Shop", "USD", "$", AppLanguage.En), CancellationToken.None);
            await scope.ServiceProvider.GetRequiredService<UpdateAppSettingsHandler>().HandleAsync(
                new UpdateAppSettingsCommand("Shop", null, null, "USD", "$", true, 10m, AppLanguage.En, false, null), CancellationToken.None);

            var store = await scope.ServiceProvider.GetRequiredService<CreateStoreHandler>()
                .HandleAsync(new CreateStoreCommand("Lamp Store"), CancellationToken.None);
            storeId = store.Value.Id;

            var lamp = await scope.ServiceProvider.GetRequiredService<CreateItemHandler>()
                .HandleAsync(new CreateItemCommand("LMP-1", "Lamp", "pcs", null, true, false, true, 0m, 0m, 5m, 2m), CancellationToken.None);
            lampId = lamp.Value.Id;

            var purchase = await scope.ServiceProvider.GetRequiredService<CreatePurchaseInvoiceHandler>().HandleAsync(
                new CreatePurchaseInvoiceCommand(
                    storeId, DateTimeOffset.UtcNow, TaxMode.Exclusive, 10m, PaidAmount: 10m, Notes: "First order",
                    [new PurchaseLineInputDto(lampId, 10m, 2m)]),
                CancellationToken.None);

            Assert.True(purchase.IsSuccess);
            Assert.Equal("PUR-00001", purchase.Value.InvoiceNumber);
            Assert.Equal(22.00m, purchase.Value.TotalAmount);
            Assert.Equal(12.00m, purchase.Value.RemainingAmount);
        }

        await using (var scope = provider.CreateAsyncScope())
        {
            // Verify item stock + avg cost
            var item = await scope.ServiceProvider.GetRequiredService<GetItemDetailHandler>()
                .HandleAsync(new GetItemDetailQuery(lampId), CancellationToken.None);
            Assert.Equal(10m, item.Value.QuantityOnHand);
            Assert.Equal(2.00m, item.Value.AvgUnitCost);

            // Verify Store payable summary + statement + non-deletable rule
            var stores = await scope.ServiceProvider.GetRequiredService<ListStoresHandler>()
                .HandleAsync(new ListStoresQuery(), CancellationToken.None);
            Assert.Equal(22.00m, stores.Value[0].TotalVolume);
            Assert.Equal(10.00m, stores.Value[0].TotalSettled);
            Assert.Equal(12.00m, stores.Value[0].OutstandingBalance);

            var statement = await scope.ServiceProvider.GetRequiredService<GetStoreStatementHandler>()
                .HandleAsync(new GetStoreStatementQuery(storeId), CancellationToken.None);
            Assert.Equal(2, statement.Value.Lines.Count);

            var deleteStore = await scope.ServiceProvider.GetRequiredService<DeleteStoreHandler>()
                .HandleAsync(new DeleteStoreCommand(storeId), CancellationToken.None);
            Assert.True(deleteStore.IsFailure);
            Assert.Equal("Contacts.HasHistory", deleteStore.Error.Code);

            // Verify LedgerEntries balanced in SQLite
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var entries = await db.LedgerEntries.AsNoTracking().ToListAsync();
            Assert.Equal(4, entries.Count);
            Assert.True(LedgerEntry.ValidateBalanced(entries).IsSuccess);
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
