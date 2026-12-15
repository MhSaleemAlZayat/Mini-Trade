using Microsoft.Extensions.Logging.Abstractions;
using MiniTrade.Application.Abstractions.Diagnostics;
using MiniTrade.Application.Abstractions.Persistence;
using MiniTrade.Application.Abstractions.Security;
using MiniTrade.Application.Abstractions.Time;
using MiniTrade.Application.Features.Payments;
using MiniTrade.Application.Validators;
using MiniTrade.Domain.Entities;
using MiniTrade.Domain.Enums;
using MiniTrade.Domain.ValueObjects;
using NSubstitute;

namespace MiniTrade.Application.Tests;

public sealed class PaymentHandlerTests
{
    [Fact]
    public async Task PayStore_OverpaymentExceedingOutstanding_IsRejected()
    {
        var payments = Substitute.For<IPaymentRepository>();
        var purchases = Substitute.For<IPurchaseRepository>();
        var stores = Substitute.For<IStoreRepository>();
        var ledger = Substitute.For<ILedgerRepository>();
        var uow = Substitute.For<IUnitOfWork>();
        var tx = Substitute.For<IDbTransactionScope>();
        var currentUser = Substitute.For<ICurrentUserService>();
        var clock = Substitute.For<IDateTimeProvider>();
        var metrics = Substitute.For<IAppMetrics>();

        var userId = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;
        currentUser.IsAuthenticated.Returns(true);
        currentUser.UserId.Returns(userId);
        clock.UtcNow.Returns(now);
        uow.BeginTransactionAsync(Arg.Any<CancellationToken>()).Returns(tx);

        var store = Store.Create("Electro Supply", null, null, null, now).Value;
        var inv = PurchaseInvoice.Create(
            "PUR-00001", store.Id, now, TaxMode.None, TaxRate.Zero, Money.FromDecimal(60m), null, userId, now,
            [new PurchaseLineDraft(Guid.NewGuid(), 1m, Money.FromDecimal(100m))]).Value;

        stores.GetByIdAsync(store.Id, Arg.Any<CancellationToken>()).Returns(store);
        purchases.ListUnpaidByStoreAsync(store.Id, Arg.Any<CancellationToken>()).Returns([inv]);

        var handler = new PayStoreHandler(
            payments, purchases, stores, ledger, uow, currentUser, clock, metrics,
            new PayStoreCommandValidator(), NullLogger<PayStoreHandler>.Instance);

        // Remaining is 40; paying 50 must fail
        var res = await handler.HandleAsync(
            new PayStoreCommand(store.Id, 50m, PaymentMethod.Cash, now),
            CancellationToken.None);

        Assert.True(res.IsFailure);
        Assert.Equal("Payment.ExceedsBalance", res.Error.Code);
        await tx.DidNotReceive().CommitAsync(Arg.Any<CancellationToken>());
    }
}
