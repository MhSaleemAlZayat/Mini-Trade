using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;
using MiniTrade.Application;
using MiniTrade.Application.Abstractions.Security;
using MiniTrade.Application.DTOs;
using MiniTrade.Application.Features.Auth;
using MiniTrade.Application.Features.Contacts;
using MiniTrade.Application.Features.Items;
using MiniTrade.Application.Features.Payments;
using MiniTrade.Application.Features.Purchases;
using MiniTrade.Application.Features.Sales;
using MiniTrade.Domain.Enums;

namespace MiniTrade.Infrastructure.Tests;

public sealed class SqlitePaymentsAndLedgerTests : IDisposable
{
    private readonly string _tempDir;
    private readonly ServiceProvider _provider;
    private readonly FakeCurrentUser _currentUser = new();

    public SqlitePaymentsAndLedgerTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "MiniTradePaymentsTests_" + Guid.NewGuid().ToString("N"));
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
    public async Task EndToEnd_PayStoreAndReceiveClientPayment_FifoAllocationAndBalancedLedger()
    {
        await DependencyInjection.InitializeDatabaseAsync(_provider);

        using var scope = _provider.CreateScope();
        var sp = scope.ServiceProvider;

        var admin = (await sp.GetRequiredService<CreateInitialAdminHandler>().HandleAsync(
            new CreateInitialAdminCommand("admin", "StrongPass1!", "Mini-Trade", "USD", "$", AppLanguage.En),
            CancellationToken.None)).Value;
        _currentUser.SignIn(admin.Id, admin.Username, admin.Role);

        var store = (await sp.GetRequiredService<CreateStoreHandler>().HandleAsync(
            new CreateStoreCommand("Wood Works", null, null, null), CancellationToken.None)).Value;
        var client = (await sp.GetRequiredService<CreateClientHandler>().HandleAsync(
            new CreateClientCommand("Gallery Shop", null, null, null), CancellationToken.None)).Value;
        var item = (await sp.GetRequiredService<CreateItemHandler>().HandleAsync(
            new CreateItemCommand("WOOD-1", "Oak Plank", "pcs", null, true, false, true, 0m, 0m, 30m, 1m, [], []),
            CancellationToken.None)).Value;

        var day1 = new DateTimeOffset(2026, 12, 10, 0, 0, 0, TimeSpan.Zero);
        var day2 = new DateTimeOffset(2026, 12, 11, 0, 0, 0, TimeSpan.Zero);

        // Two unpaid purchases: $100 on day1, $50 on day2 -> $150 total payable
        var pur1 = (await sp.GetRequiredService<CreatePurchaseInvoiceHandler>().HandleAsync(
            new CreatePurchaseInvoiceCommand(store.Id, day1, TaxMode.None, 0m, 0m, null, [new PurchaseLineInputDto(item.Id, 10m, 10m)]),
            CancellationToken.None)).Value;
        var pur2 = (await sp.GetRequiredService<CreatePurchaseInvoiceHandler>().HandleAsync(
            new CreatePurchaseInvoiceCommand(store.Id, day2, TaxMode.None, 0m, 0m, null, [new PurchaseLineInputDto(item.Id, 5m, 10m)]),
            CancellationToken.None)).Value;

        // Pay $120 FIFO -> pur1 ($100) becomes Paid, pur2 ($50) becomes Partial ($20 paid, $30 left)
        var payRes = await sp.GetRequiredService<PayStoreHandler>().HandleAsync(
            new PayStoreCommand(store.Id, 120m, PaymentMethod.Cash, day2, Reference: "CHQ-1"),
            CancellationToken.None);
        Assert.True(payRes.IsSuccess, payRes.IsFailure ? payRes.Error.Message : "");
        Assert.Equal("PAY-00001", payRes.Value.PaymentNumber);

        var pur1After = (await sp.GetRequiredService<GetPurchaseDetailHandler>().HandleAsync(new GetPurchaseDetailQuery(pur1.Id), CancellationToken.None)).Value;
        var pur2After = (await sp.GetRequiredService<GetPurchaseDetailHandler>().HandleAsync(new GetPurchaseDetailQuery(pur2.Id), CancellationToken.None)).Value;
        Assert.Equal(PaymentStatus.Paid, pur1After.Status);
        Assert.Equal(PaymentStatus.Partial, pur2After.Status);
        Assert.Equal(20m, pur2After.PaidAmount);
        Assert.Equal(30m, pur2After.RemainingAmount);

        // Overpaying remaining $30 with $40 fails
        var overpay = await sp.GetRequiredService<PayStoreHandler>().HandleAsync(
            new PayStoreCommand(store.Id, 40m, PaymentMethod.Cash, day2), CancellationToken.None);
        Assert.True(overpay.IsFailure);
        Assert.Equal("Payment.ExceedsBalance", overpay.Error.Code);

        // Unpaid sale of $150 to client -> collect $90 linked to that invoice
        var sale = (await sp.GetRequiredService<CreateSalesInvoiceHandler>().HandleAsync(
            new CreateSalesInvoiceCommand(client.Id, day2, TaxMode.None, 0m, 0m, null, [new SalesLineInputDto(item.Id, 5m, 30m)]),
            CancellationToken.None)).Value;

        var rctRes = await sp.GetRequiredService<ReceiveClientPaymentHandler>().HandleAsync(
            new ReceiveClientPaymentCommand(client.Id, 90m, PaymentMethod.Bank, day2, SalesInvoiceId: sale.Id, Reference: "WIRE-9"),
            CancellationToken.None);
        Assert.True(rctRes.IsSuccess, rctRes.IsFailure ? rctRes.Error.Message : "");
        Assert.Equal("RCT-00001", rctRes.Value.PaymentNumber);
        Assert.Equal(sale.InvoiceNumber, rctRes.Value.InvoiceNumber);

        var saleAfter = (await sp.GetRequiredService<GetSalesDetailHandler>().HandleAsync(new GetSalesDetailQuery(sale.Id), CancellationToken.None)).Value;
        Assert.Equal(PaymentStatus.Partial, saleAfter.Status);
        Assert.Equal(90m, saleAfter.PaidAmount);
        Assert.Equal(60m, saleAfter.RemainingAmount);

        // Query ledger & assert every TransactionGroupId balances (Sum(Debit) == Sum(Credit))
        var ledger = (await sp.GetRequiredService<QueryLedgerEntriesHandler>().HandleAsync(
            new QueryLedgerEntriesQuery(new LedgerFilter()), CancellationToken.None)).Value;
        Assert.NotEmpty(ledger);
        foreach (var group in ledger.GroupBy(e => e.TransactionGroupId))
        {
            Assert.Equal(group.Sum(e => e.DebitAmount), group.Sum(e => e.CreditAmount));
        }

        var paymentsList = (await sp.GetRequiredService<ListPaymentsHandler>().HandleAsync(
            new ListPaymentsQuery(new PaymentFilter()), CancellationToken.None)).Value;
        Assert.Equal(2, paymentsList.Count);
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
