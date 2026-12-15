using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;
using MiniTrade.Application;
using MiniTrade.Application.Abstractions.Security;
using MiniTrade.Application.DTOs;
using MiniTrade.Application.Features.Auth;
using MiniTrade.Application.Features.Contacts;
using MiniTrade.Application.Features.Items;
using MiniTrade.Application.Features.Manufacturing;
using MiniTrade.Application.Features.Payments;
using MiniTrade.Application.Features.Purchases;
using MiniTrade.Application.Features.Reports;
using MiniTrade.Application.Features.Sales;
using MiniTrade.Domain.Enums;

namespace MiniTrade.Infrastructure.Tests;

public sealed class SqliteReportsAndDashboardTests : IDisposable
{
    private readonly string _tempDir;
    private readonly ServiceProvider _provider;
    private readonly FakeCurrentUser _currentUser = new();

    public SqliteReportsAndDashboardTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "MiniTradeReportsTests_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_tempDir);

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddApplication();
        services.AddInfrastructure(new InfrastructureOptions(
            Path.Combine(_tempDir, "test.db"),
            Path.Combine(_tempDir, "logs")));
        services.AddSingleton<ICurrentUserService>(_currentUser);

        _provider = services.BuildServiceProvider();
    }

    [Fact]
    public async Task EndToEnd_PurchaseAssembleSellPay_AllReportsAndDashboardReconcile100Percent()
    {
        await DependencyInjection.InitializeDatabaseAsync(_provider);

        using var scope = _provider.CreateScope();
        var sp = scope.ServiceProvider;

        var admin = (await sp.GetRequiredService<CreateInitialAdminHandler>().HandleAsync(
            new CreateInitialAdminCommand("admin", "StrongPass1!", "Craft Studio", "USD", "$", AppLanguage.En),
            CancellationToken.None)).Value;
        _currentUser.SignIn(admin.Id, admin.Username, admin.Role);

        var store = (await sp.GetRequiredService<CreateStoreHandler>().HandleAsync(
            new CreateStoreCommand("Parts Warehouse", null, null, null), CancellationToken.None)).Value;
        var client = (await sp.GetRequiredService<CreateClientHandler>().HandleAsync(
            new CreateClientCommand("Boutique Client", null, null, null), CancellationToken.None)).Value;

        var lamp = (await sp.GetRequiredService<CreateItemHandler>().HandleAsync(
            new CreateItemCommand("LMP-1", "LED Lamp", "pcs", null, true, false, true, 0m, 0m, 15m, 1m, [], []), CancellationToken.None)).Value;
        var wood = (await sp.GetRequiredService<CreateItemHandler>().HandleAsync(
            new CreateItemCommand("WOD-1", "Wood Base", "pcs", null, true, false, false, 0m, 0m, 0m, 1m, [], []), CancellationToken.None)).Value;
        var vase = (await sp.GetRequiredService<CreateItemHandler>().HandleAsync(
            new CreateItemCommand("VAS-1", "Lit Wood Vase", "pcs", null, false, true, true, 0m, 0m, 60m, 1m, [], []), CancellationToken.None)).Value;

        var today = new DateTimeOffset(DateTime.UtcNow.Date, TimeSpan.Zero);

        // 1. Purchase 2 Lamps @ $10 ($20) + 2 Wood @ $5 ($10) = $30 total; pay $10 cash, $20 payable
        var pur = await sp.GetRequiredService<CreatePurchaseInvoiceHandler>().HandleAsync(
            new CreatePurchaseInvoiceCommand(store.Id, today, TaxMode.None, 0m, 10m, null,
            [
                new PurchaseLineInputDto(lamp.Id, 2m, 10m),
                new PurchaseLineInputDto(wood.Id, 2m, 5m)
            ]), CancellationToken.None);
        Assert.True(pur.IsSuccess);

        // 2. Assemble 2 Vases using 2 Lamps ($20) + 2 Wood ($10) + $10 labor = $40 total ($20/vase)
        var prod = await sp.GetRequiredService<ExecuteProductionOrderHandler>().HandleAsync(
            new ExecuteProductionOrderCommand(vase.Id, 2m, 10m, today, null, "Batch 1",
            [
                new ProductionComponentInputDto(lamp.Id, 2m),
                new ProductionComponentInputDto(wood.Id, 2m)
            ]), CancellationToken.None);
        Assert.True(prod.IsSuccess);

        // 3. Sell 1 Vase @ $60 (COGS = $20, Gross Profit = $40); client pays $25 cash, $35 receivable
        var sale = await sp.GetRequiredService<CreateSalesInvoiceHandler>().HandleAsync(
            new CreateSalesInvoiceCommand(client.Id, today, TaxMode.None, 0m, 25m, null,
            [new SalesLineInputDto(vase.Id, 1m, 60m)]), CancellationToken.None);
        Assert.True(sale.IsSuccess);

        // 4. Pay Store $5 (payable $20 -> $15) & Collect from Client $15 (receivable $35 -> $20)
        Assert.True((await sp.GetRequiredService<PayStoreHandler>().HandleAsync(
            new PayStoreCommand(store.Id, 5m, PaymentMethod.Cash, today), CancellationToken.None)).IsSuccess);
        Assert.True((await sp.GetRequiredService<ReceiveClientPaymentHandler>().HandleAsync(
            new ReceiveClientPaymentCommand(client.Id, 15m, PaymentMethod.Cash, today), CancellationToken.None)).IsSuccess);

        // Expected Net Cash: -10 (purchase) +25 (sale) -5 (pay store) +15 (collect client) = +25
        // Expected Remaining Inventory: 1 Vase @ $20 = $20 (Lamps=0, Wood=0)
        // Expected Payables: $15, Receivables: $20
        var dash = (await sp.GetRequiredService<GetDashboardSummaryHandler>().HandleAsync(new GetDashboardSummaryQuery(), CancellationToken.None)).Value;
        Assert.Equal(25m, dash.CashBalance);
        Assert.Equal(15m, dash.TotalPayables);
        Assert.Equal(20m, dash.TotalReceivables);
        Assert.Equal(20m, dash.InventoryValuation);
        Assert.Equal(60m, dash.MonthSalesRevenue);
        Assert.Equal(20m, dash.MonthCogs);
        Assert.Equal(40m, dash.MonthGrossProfit);

        var payables = (await sp.GetRequiredService<GetPayablesReportHandler>().HandleAsync(new GetPayablesReportQuery(), CancellationToken.None)).Value;
        Assert.Equal(15m, payables.TotalPayables);
        Assert.Single(payables.Stores);

        var receivables = (await sp.GetRequiredService<GetReceivablesReportHandler>().HandleAsync(new GetReceivablesReportQuery(), CancellationToken.None)).Value;
        Assert.Equal(20m, receivables.TotalReceivables);
        Assert.Single(receivables.Clients);

        var valuation = (await sp.GetRequiredService<GetInventoryValuationHandler>().HandleAsync(new GetInventoryValuationQuery(), CancellationToken.None)).Value;
        Assert.Equal(20m, valuation.TotalValuation);
        Assert.Equal(3, valuation.TotalItems);

        var pnl = (await sp.GetRequiredService<GetProfitAndLossHandler>().HandleAsync(
            new GetProfitAndLossQuery(today.AddDays(-1), today.AddDays(1)), CancellationToken.None)).Value;
        Assert.Equal(60m, pnl.GrossSalesRevenue);
        Assert.Equal(20m, pnl.TotalCogs);
        Assert.Equal(40m, pnl.GrossProfit);
        Assert.Equal(40m, pnl.CashInflow);  // 25 + 15
        Assert.Equal(15m, pnl.CashOutflow); // 10 + 5
        Assert.Equal(25m, pnl.NetCashChange);

        var prodHist = (await sp.GetRequiredService<GetProductionHistoryHandler>().HandleAsync(
            new GetProductionHistoryQuery(today.AddDays(-1), today.AddDays(1), vase.Id), CancellationToken.None)).Value;
        Assert.Equal(1, prodHist.TotalOrders);
        Assert.Equal(2m, prodHist.TotalOutputQuantity);
        Assert.Equal(40m, prodHist.TotalProductionCost);
    }

    public void Dispose()
    {
        _provider.Dispose();
        SqliteConnection.ClearAllPools();
        if (Directory.Exists(_tempDir))
        {
            try { Directory.Delete(_tempDir, recursive: true); } catch { }
        }
    }

    private sealed class FakeCurrentUser : ICurrentUserService
    {
        public Guid? UserId { get; private set; }
        public string? Username { get; private set; }
        public UserRole? Role { get; private set; }
        public bool IsAuthenticated => UserId.HasValue;
        public void SignIn(Guid userId, string username, UserRole role) { UserId = userId; Username = username; Role = role; }
        public void SignOut() { UserId = null; Username = null; Role = null; }
    }
}
