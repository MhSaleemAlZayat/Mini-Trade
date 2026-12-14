using System.IO;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using MiniTrade.App.Services;
using MiniTrade.App.ViewModels;
using MiniTrade.Application;
using MiniTrade.Application.Abstractions.Security;
using MiniTrade.Domain.Enums;
using MiniTrade.Infrastructure;

namespace MiniTrade.App.Tests;

public sealed class InventoryViewModelTests : IDisposable
{
    private readonly string _tempDir;
    private readonly string _dbPath;

    public InventoryViewModelTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "minitrade-app-vm-tests", Guid.NewGuid().ToString("N"));
        _dbPath = Path.Combine(_tempDir, "minitrade.db");
        Directory.CreateDirectory(_tempDir);
    }

    [Fact]
    public async Task OnTheFlyCategoryAndTypeCreation_SelectsTagsAndSavesProduct()
    {
        var services = new ServiceCollection();
        services.AddLogging(b => b.SetMinimumLevel(LogLevel.Warning));
        services.AddSingleton<ICurrentUserService>(new TestUser());
        services.AddSingleton<ILocalizationService, LocalizationService>();
        services.AddSingleton<IDialogService>(NSubstitute.Substitute.For<IDialogService>());
        services.AddApplication();
        services.AddInfrastructure(new InfrastructureOptions(_dbPath, Path.Combine(_tempDir, "logs")));
        services.AddTransient<InventoryViewModel>();

        await using var provider = services.BuildServiceProvider();
        await MiniTrade.Infrastructure.DependencyInjection.InitializeDatabaseAsync(provider);

        var vm = provider.GetRequiredService<InventoryViewModel>();
        await vm.InitializeAsync();

        vm.NewCategoryOnFly = "Lighting";
        await vm.AddCategoryOnTheFlyCommand.ExecuteAsync(null);
        vm.NewCategoryOnFly = "Decor";
        await vm.AddCategoryOnTheFlyCommand.ExecuteAsync(null);

        vm.NewTypeOnFly = "Electrical";
        await vm.AddTypeOnTheFlyCommand.ExecuteAsync(null);

        Assert.Equal(2, vm.EditorCategories.Count(c => c.IsSelected));
        Assert.Single(vm.EditorItemTypes, t => t.IsSelected && t.Name == "Electrical");

        vm.SkuInput = "LMP-99";
        vm.NameInput = "Desk Lamp";
        vm.UnitInput = "pcs";
        vm.InitialQtyText = "4";
        vm.InitialCostText = "5.00";
        vm.SalePriceText = "12.00";
        await vm.SaveItemCommand.ExecuteAsync(null);

        Assert.Single(vm.Items);
        Assert.Equal("LMP-99", vm.Items[0].Sku);
        Assert.Contains("Decor", vm.Items[0].CategoriesDisplay);
        Assert.Contains("Lighting", vm.Items[0].CategoriesDisplay);
        Assert.Equal("Electrical", vm.Items[0].ItemTypesDisplay);
    }

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        if (Directory.Exists(_tempDir))
        {
            Directory.Delete(_tempDir, recursive: true);
        }
    }

    private sealed class TestUser : ICurrentUserService
    {
        public Guid? UserId { get; } = Guid.NewGuid();
        public string? Username => "admin";
        public UserRole? Role => UserRole.Admin;
        public bool IsAuthenticated => true;
    }
}
