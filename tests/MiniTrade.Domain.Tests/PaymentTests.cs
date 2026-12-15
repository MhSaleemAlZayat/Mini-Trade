using MiniTrade.Domain.Entities;
using MiniTrade.Domain.Enums;
using MiniTrade.Domain.ValueObjects;

namespace MiniTrade.Domain.Tests;

public sealed class PaymentTests
{
    [Fact]
    public void CreateToStore_ValidPayment_Succeeds()
    {
        var now = DateTimeOffset.UtcNow;
        var storeId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        var res = Payment.CreateToStore("PAY-00001", storeId, null, Money.FromDecimal(40m), PaymentMethod.Cash, now, "REF-1", "Partial", userId, now);

        Assert.True(res.IsSuccess);
        Assert.Equal(PaymentDirection.ToStore, res.Value.Direction);
        Assert.Equal(storeId, res.Value.StoreId);
        Assert.Null(res.Value.ClientId);
        Assert.Equal(40m, res.Value.Amount.ToDecimal());
    }

    [Fact]
    public void CreateFromClient_ZeroAmount_ReturnsValidationError()
    {
        var now = DateTimeOffset.UtcNow;
        var res = Payment.CreateFromClient("RCT-00001", Guid.NewGuid(), null, Money.Zero, PaymentMethod.Bank, now, null, null, Guid.NewGuid(), now);

        Assert.True(res.IsFailure);
        Assert.Equal("Payment.AmountInvalid", res.Error.Code);
    }
}
