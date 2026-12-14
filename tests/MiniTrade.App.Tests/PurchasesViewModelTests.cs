using System.IO;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using MiniTrade.App.Services;
using MiniTrade.App.ViewModels;
using MiniTrade.Application;
using MiniTrade.Application.Abstractions.Security;
using MiniTrade.Application.Features.Contacts;
using MiniTrade.Application.Features.Items;
using MiniTrade.Domain.Enums;
using MiniTrade.Infrastructure;

namespace MiniTrade.App.Tests;

public sealed class PurchasesViewModelTests : IDisposable
{
    private readonly string _tempDir;
    private readonly string _dbPath;

    public PurchasesViewModelTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "minitrade-pur-vm-tests", Guid.NewGuid().ToString("N"));
        _dbPath = Path.Combine(_tempDir, "minitrade.db");
        Directory.CreateDirectory(_tempDir);
    }

    [Fact]
    public async Task PostPurchase_ShowsInlineErrorsWhenMissingAndSucceedsWithLocalDateTimeToday()
    {
        var services = new ServiceCollection();
        services.AddLogging(b => b.SetMinimumLevel(LogLevel.Warning));
        services.AddSingleton<ICurrentUserService>(new TestUser());
        services.AddSingleton<ILocalizationService, LocalizationService>();
        services.AddApplication();
        services.AddInfrastructure(new InfrastructureOptions(_dbPath, Path.Combine(_tempDir, "logs")));
        services.AddTransient<PurchasesViewModel>();

        await using var provider = services.BuildServiceProvider();
        await MiniTrade.Infrastructure.DependencyInjection.InitializeDatabaseAsync(provider);

        await using (var seed = provider.CreateAsyncScope())
        {
            await seed.ServiceProvider.GetRequiredService<CreateStoreHandler>()
                .HandleAsync(new CreateStoreCommand("Supply Store"), CancellationToken.None);
            await seed.ServiceProvider.GetRequiredService<CreateItemHandler>()
                .HandleAsync(new CreateItemCommand("BAT-1", "Battery", "pcs", null, true, false, true, 0m, 0m, 3m, 1m), CancellationToken.None);
        }

        var vm = provider.GetRequiredService<PurchasesViewModel>();
        await vm.InitializeAsync();

        // Missing store, null date, empty lines -> inline validation errors
        vm.SelectedStore = null;
        vm.InvoiceDate = null;
        await vm.PostPurchaseCommand.ExecuteAsync(null);

        Assert.NotNull(vm.StoreError);
        Assert.NotNull(vm.InvoiceDateError);
        Assert.NotNull(vm.LinesError);

        // Now fill valid inputs using DateTime.Today (DateTimeKind.Local)
        vm.SelectedStore = vm.ActiveStores[0];
        vm.InvoiceDate = DateTime.Today;
        vm.SelectedItem = vm.PurchasableItems[0];
        vm.LineQuantityText = "5";
        vm.LineUnitPriceText = "2";
        vm.AddLineCommand.Execute(null);
        vm.PayFullCommand.Execute(null);

        await vm.PostPurchaseCommand.ExecuteAsync(null);

        Assert.Null(vm.StoreError);
        Assert.Null(vm.InvoiceDateError);
        Assert.Null(vm.LinesError);
        Assert.Single(vm.Purchases);
        Assert.Equal("PUR-00001", vm.Purchases[0].InvoiceNumber);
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
