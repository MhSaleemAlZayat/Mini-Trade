using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MiniTrade.Application;
using MiniTrade.Application.Abstractions.Security;
using MiniTrade.Application.DTOs;
using MiniTrade.Application.Features.Auth;
using MiniTrade.Application.Features.Contacts;
using MiniTrade.Application.Features.Items;
using MiniTrade.Application.Features.Sales;
using MiniTrade.Application.Features.Settings;
using MiniTrade.Domain.Enums;
using MiniTrade.Infrastructure.Persistence;

namespace MiniTrade.Infrastructure.Tests;

public sealed class SqliteSalesAndPdfTests : IDisposable
{
    private readonly string _tempDir;
    private readonly ServiceProvider _provider;
    private readonly FakeCurrentUser _currentUser = new();

    public SqliteSalesAndPdfTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "MiniTradeSalesTests_" + Guid.NewGuid().ToString("N"));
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
    public async Task EndToEnd_SaleDeductsStock_UpdatesClientReceivables_BlocksDelete_AndGeneratesBilingualPdfs()
    {
        await DependencyInjection.InitializeDatabaseAsync(_provider);

        using var scope = _provider.CreateScope();
        var sp = scope.ServiceProvider;

        var adminRes = await sp.GetRequiredService<CreateInitialAdminHandler>().HandleAsync(
            new CreateInitialAdminCommand("admin", "StrongPass1!", "Mini-Trade Studio", "USD", "$", AppLanguage.En),
            CancellationToken.None);
        Assert.True(adminRes.IsSuccess);
        _currentUser.SignIn(adminRes.Value.Id, adminRes.Value.Username, adminRes.Value.Role);

        // Enable VAT in settings
        var settingsUpdate = await sp.GetRequiredService<UpdateAppSettingsHandler>().HandleAsync(
            new UpdateAppSettingsCommand("Mini-Trade Studio", "123 Craft St", "+1-555-0100", "USD", "$", true, 10m, AppLanguage.En, false, null, AppThemeMode.System),
            CancellationToken.None);
        Assert.True(settingsUpdate.IsSuccess);

        // Create Client & Sellable Item (e.g. Vase with initial stock 5, cost 30, sale price 80)
        var clientRes = await sp.GetRequiredService<CreateClientHandler>().HandleAsync(
            new CreateClientCommand("Acme Home Decor", "+1-555-0200", "45 Market Rd", "VIP"),
            CancellationToken.None);
        Assert.True(clientRes.IsSuccess);

        var vaseRes = await sp.GetRequiredService<CreateItemHandler>().HandleAsync(
            new CreateItemCommand("VAS-01", "Smart Vase", "pcs", "Assembled", false, true, true, 5m, 30m, 80m, 1m, [], []),
            CancellationToken.None);
        Assert.True(vaseRes.IsSuccess);

        // Post partial-payment sale with 10% Exclusive VAT: 2 * 80 = 160 + 16 VAT = 176 total; paid 100, remaining 76; COGS = 2 * 30 = 60
        var saleDate = new DateTimeOffset(2026, 12, 14, 0, 0, 0, TimeSpan.Zero);
        var saleRes = await sp.GetRequiredService<CreateSalesInvoiceHandler>().HandleAsync(
            new CreateSalesInvoiceCommand(
                clientRes.Value.Id,
                saleDate,
                TaxMode.Exclusive,
                10m,
                100m,
                "Deliver in box",
                [new SalesLineInputDto(vaseRes.Value.Id, 2m, 80m)]),
            CancellationToken.None);

        Assert.True(saleRes.IsSuccess, saleRes.IsFailure ? saleRes.Error.Message : "");
        var sale = saleRes.Value;
        Assert.Equal("SAL-00001", sale.InvoiceNumber);
        Assert.Equal(160m, sale.Subtotal);
        Assert.Equal(16m, sale.TaxAmount);
        Assert.Equal(176m, sale.TotalAmount);
        Assert.Equal(100m, sale.PaidAmount);
        Assert.Equal(76m, sale.RemainingAmount);
        Assert.Equal(60m, sale.TotalCogs);
        Assert.Equal(100m, sale.GrossProfit);
        Assert.Equal(PaymentStatus.Partial, sale.Status);

        // Verify stock deducted from 5 -> 3
        var itemAfter = await sp.GetRequiredService<GetItemDetailHandler>().HandleAsync(
            new GetItemDetailQuery(vaseRes.Value.Id), CancellationToken.None);
        Assert.Equal(3m, itemAfter.Value.QuantityOnHand);

        // Verify balanced ledger entries
        var db = sp.GetRequiredService<AppDbContext>();
        var ledger = await db.LedgerEntries.Where(l => l.ReferenceId == sale.Id).ToListAsync();
        Assert.Equal(6, ledger.Count); // Cash, AR, Revenue, TaxOutput, COGS, Inventory
        Assert.Equal(ledger.Sum(l => l.DebitAmount.MinorUnits), ledger.Sum(l => l.CreditAmount.MinorUnits));

        // Verify client receivables & statement, and that client cannot be deleted
        var statement = await sp.GetRequiredService<GetClientStatementHandler>().HandleAsync(
            new GetClientStatementQuery(clientRes.Value.Id), CancellationToken.None);
        Assert.True(statement.IsSuccess);
        Assert.Equal(176m, statement.Value.Contact.TotalVolume);
        Assert.Equal(100m, statement.Value.Contact.TotalSettled);
        Assert.Equal(76m, statement.Value.Contact.OutstandingBalance);
        Assert.Equal(2, statement.Value.Lines.Count);

        var deleteAttempt = await sp.GetRequiredService<DeleteClientHandler>().HandleAsync(
            new DeleteClientCommand(clientRes.Value.Id), CancellationToken.None);
        Assert.True(deleteAttempt.IsFailure);
        Assert.Equal("Contacts.HasHistory", deleteAttempt.Error.Code);

        // Generate English LTR and Arabic RTL PDFs (with VAT)
        var pdfHandler = sp.GetRequiredService<ExportSalesInvoicePdfHandler>();
        var enPath = Path.Combine(_tempDir, "invoice-en.pdf");
        var arPath = Path.Combine(_tempDir, "invoice-ar.pdf");

        var enPdf = await pdfHandler.HandleAsync(new ExportSalesInvoicePdfCommand(sale.Id, enPath, AppLanguage.En), CancellationToken.None);
        var arPdf = await pdfHandler.HandleAsync(new ExportSalesInvoicePdfCommand(sale.Id, arPath, AppLanguage.Ar), CancellationToken.None);

        Assert.True(enPdf.IsSuccess, enPdf.IsFailure ? enPdf.Error.Message : "");
        Assert.True(arPdf.IsSuccess, arPdf.IsFailure ? arPdf.Error.Message : "");
        AssertValidPdf(enPath);
        AssertValidPdf(arPath);

        // Also test a VAT-free sale PDF
        var noVatSale = await sp.GetRequiredService<CreateSalesInvoiceHandler>().HandleAsync(
            new CreateSalesInvoiceCommand(
                clientRes.Value.Id,
                saleDate,
                TaxMode.None,
                0m,
                80m,
                null,
                [new SalesLineInputDto(vaseRes.Value.Id, 1m, 80m)]),
            CancellationToken.None);
        Assert.True(noVatSale.IsSuccess);
        var noVatPdfPath = Path.Combine(_tempDir, "invoice-novat.pdf");
        var noVatPdf = await pdfHandler.HandleAsync(new ExportSalesInvoicePdfCommand(noVatSale.Value.Id, noVatPdfPath, AppLanguage.En), CancellationToken.None);
        Assert.True(noVatPdf.IsSuccess);
        AssertValidPdf(noVatPdfPath);
    }

    private static void AssertValidPdf(string path)
    {
        Assert.True(File.Exists(path));
        var bytes = File.ReadAllBytes(path);
        Assert.True(bytes.Length > 1000);
        Assert.Equal((byte)'%', bytes[0]);
        Assert.Equal((byte)'P', bytes[1]);
        Assert.Equal((byte)'D', bytes[2]);
        Assert.Equal((byte)'F', bytes[3]);
        Assert.Equal((byte)'-', bytes[4]);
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
