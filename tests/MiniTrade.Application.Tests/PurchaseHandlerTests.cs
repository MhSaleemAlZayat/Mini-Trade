using Microsoft.Extensions.Logging.Abstractions;
using MiniTrade.Application.Abstractions.Diagnostics;
using MiniTrade.Application.Abstractions.Persistence;
using MiniTrade.Application.Abstractions.Security;
using MiniTrade.Application.Abstractions.Time;
using MiniTrade.Application.DTOs;
using MiniTrade.Application.Features.Purchases;
using MiniTrade.Application.Validators;
using MiniTrade.Domain.Entities;
using MiniTrade.Domain.Enums;
using MiniTrade.Domain.ValueObjects;
using NSubstitute;

namespace MiniTrade.Application.Tests;

public sealed class PurchaseHandlerTests
{
    private readonly IPurchaseRepository _purchases = Substitute.For<IPurchaseRepository>();
    private readonly IStoreRepository _stores = Substitute.For<IStoreRepository>();
    private readonly IItemRepository _items = Substitute.For<IItemRepository>();
    private readonly ISettingsRepository _settings = Substitute.For<ISettingsRepository>();
    private readonly ILedgerRepository _ledger = Substitute.For<ILedgerRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly IDbTransactionScope _tx = Substitute.For<IDbTransactionScope>();
    private readonly ICurrentUserService _currentUser = Substitute.For<ICurrentUserService>();
    private readonly IDateTimeProvider _clock = Substitute.For<IDateTimeProvider>();
    private readonly IAppMetrics _metrics = Substitute.For<IAppMetrics>();

    public PurchaseHandlerTests()
    {
        _unitOfWork.BeginTransactionAsync(Arg.Any<CancellationToken>()).Returns(_tx);
        _clock.UtcNow.Returns(new DateTimeOffset(2026, 12, 14, 6, 30, 0, TimeSpan.Zero));
        _currentUser.IsAuthenticated.Returns(true);
        _currentUser.UserId.Returns(Guid.NewGuid());
        _currentUser.Role.Returns(UserRole.Admin);
        _purchases.GetNextInvoiceNumberAsync(Arg.Any<CancellationToken>()).Returns("PUR-00001");
        _settings.GetAsync(Arg.Any<CancellationToken>())
            .Returns(AppSettings.Create("Shop", null, null, "USD", "$", true, TaxRate.Create(10m).Value, AppLanguage.En).Value);
    }

    [Fact]
    public async Task CreatePurchase_PartialPaymentWithVat_UpdatesWeightedAvgCostAndPostsBalancedLedger()
    {
        var store = Store.Create("Lamp Supply", null, null, null, _clock.UtcNow).Value;
        var lamp = Item.Create(
            Sku.Create("LMP-01").Value, "Lamp", "pcs", null,
            true, false, true, 10m, Money.FromDecimal(2m), Money.FromDecimal(6m), 2m, _clock.UtcNow).Value;

        _stores.GetByIdAsync(store.Id, Arg.Any<CancellationToken>()).Returns(store);
        _items.GetByIdAsync(lamp.Id, Arg.Any<CancellationToken>()).Returns(lamp);

        IReadOnlyList<LedgerEntry>? capturedLedger = null;
        await _ledger.AddRangeAsync(
            Arg.Do<IEnumerable<LedgerEntry>>(e => capturedLedger = e.ToList()),
            Arg.Any<CancellationToken>());

        var handler = CreateHandler();
        var result = await handler.HandleAsync(
            new CreatePurchaseInvoiceCommand(
                store.Id, _clock.UtcNow, TaxMode.Exclusive, 10m, PaidAmount: 20m, Notes: "Batch 2",
                [new PurchaseLineInputDto(lamp.Id, 10m, 4m)]),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal("PUR-00001", result.Value.InvoiceNumber);
        Assert.Equal(40.00m, result.Value.Subtotal);
        Assert.Equal(4.00m, result.Value.TaxAmount);
        Assert.Equal(44.00m, result.Value.TotalAmount);
        Assert.Equal(24.00m, result.Value.RemainingAmount);
        Assert.Equal(PaymentStatus.Partial, result.Value.Status);

        // Weighted average: (10*2 + 10*4) / 20 = 3.00
        Assert.Equal(20m, lamp.QuantityOnHand);
        Assert.Equal(3.00m, lamp.AvgUnitCost.ToDecimal());

        Assert.NotNull(capturedLedger);
        Assert.True(LedgerEntry.ValidateBalanced(capturedLedger!).IsSuccess);
        await _tx.Received(1).CommitAsync(Arg.Any<CancellationToken>());
        _metrics.Received(1).RecordTransactionPosted("purchase", Arg.Any<double>());
    }

    [Fact]
    public async Task CreatePurchase_DisabledStore_ReturnsValidationError()
    {
        var store = Store.Create("Disabled Store", null, null, null, _clock.UtcNow).Value;
        store.SetActive(false);
        _stores.GetByIdAsync(store.Id, Arg.Any<CancellationToken>()).Returns(store);

        var handler = CreateHandler();
        var result = await handler.HandleAsync(
            new CreatePurchaseInvoiceCommand(
                store.Id, _clock.UtcNow, TaxMode.None, 0m, 0m, null,
                [new PurchaseLineInputDto(Guid.NewGuid(), 1m, 5m)]),
            CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal("Contacts.StoreInactive", result.Error.Code);
    }

    private CreatePurchaseInvoiceHandler CreateHandler() => new(
        _purchases, _stores, _items, _settings, _ledger, _unitOfWork,
        _currentUser, _clock, _metrics,
        new CreatePurchaseInvoiceCommandValidator(),
        NullLogger<CreatePurchaseInvoiceHandler>.Instance);
}
