using MiniTrade.Domain.Entities;
using MiniTrade.Domain.Enums;
using MiniTrade.Domain.ValueObjects;

namespace MiniTrade.Domain.Tests;

public sealed class SalesTests
{
    [Fact]
    public void Create_WithExclusiveTaxAndPartialPayment_ComputesTotalsCogsAndGrossProfit()
    {
        var clientId = Guid.NewGuid();
        var itemId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var now = new DateTimeOffset(2026, 12, 14, 12, 0, 0, TimeSpan.Zero);

        var result = SalesInvoice.Create(
            "SAL-00001",
            clientId,
            now,
            TaxMode.Exclusive,
            TaxRate.Create(15m).Value,
            Money.FromDecimal(100m),
            "First order",
            userId,
            now,
            [new SalesLineDraft(itemId, 2m, Money.FromDecimal(100m), Money.FromDecimal(45m))]);

        Assert.True(result.IsSuccess);
        var inv = result.Value;
        Assert.Equal(200m, inv.Subtotal.ToDecimal());
        Assert.Equal(30m, inv.TaxAmount.ToDecimal());
        Assert.Equal(230m, inv.TotalAmount.ToDecimal());
        Assert.Equal(100m, inv.PaidAmount.ToDecimal());
        Assert.Equal(130m, inv.RemainingAmount.ToDecimal());
        Assert.Equal(90m, inv.TotalCogs.ToDecimal());
        Assert.Equal(110m, inv.GrossProfit.ToDecimal());
        Assert.Equal(PaymentStatus.Partial, inv.PaymentStatus);
    }

    [Fact]
    public void Create_WithZeroPaid_SetsUnpaidStatus()
    {
        var now = DateTimeOffset.UtcNow;
        var result = SalesInvoice.Create(
            "SAL-00002",
            Guid.NewGuid(),
            now,
            TaxMode.None,
            TaxRate.Zero,
            Money.Zero,
            null,
            Guid.NewGuid(),
            now,
            [new SalesLineDraft(Guid.NewGuid(), 1m, Money.FromDecimal(50m), Money.FromDecimal(20m))]);

        Assert.True(result.IsSuccess);
        Assert.Equal(PaymentStatus.Unpaid, result.Value.PaymentStatus);
        Assert.Equal(50m, result.Value.RemainingAmount.ToDecimal());
    }

    [Fact]
    public void Create_WhenPaidExceedsTotal_ReturnsValidationError()
    {
        var now = DateTimeOffset.UtcNow;
        var result = SalesInvoice.Create(
            "SAL-00003",
            Guid.NewGuid(),
            now,
            TaxMode.None,
            TaxRate.Zero,
            Money.FromDecimal(60m),
            null,
            Guid.NewGuid(),
            now,
            [new SalesLineDraft(Guid.NewGuid(), 1m, Money.FromDecimal(50m), Money.FromDecimal(20m))]);

        Assert.True(result.IsFailure);
        Assert.Equal("Sales.PaidAmountInvalid", result.Error.Code);
    }
}
