using MiniTrade.Domain.Common;
using MiniTrade.Domain.Entities;
using MiniTrade.Domain.Enums;
using MiniTrade.Domain.ValueObjects;

namespace MiniTrade.Domain.Tests;

public sealed class PurchaseAndTaxTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 14, 6, 0, 0, TimeSpan.Zero);

    [Fact]
    public void TaxCalculator_ExclusiveAndInclusive_ComputeExactNetAndTax()
    {
        var rate = TaxRate.Create(14m).Value;

        var exclusive = TaxCalculator.CalculateLine(10m, Money.FromDecimal(10m), TaxMode.Exclusive, rate);
        Assert.Equal(100.00m, exclusive.NetTotal.ToDecimal());
        Assert.Equal(14.00m, exclusive.TaxAmount.ToDecimal());
        Assert.Equal(114.00m, exclusive.GrossTotal.ToDecimal());
        Assert.Equal(10.00m, exclusive.NetUnitCost.ToDecimal());

        var inclusive = TaxCalculator.CalculateLine(1m, Money.FromDecimal(114m), TaxMode.Inclusive, rate);
        Assert.Equal(100.00m, inclusive.NetTotal.ToDecimal());
        Assert.Equal(14.00m, inclusive.TaxAmount.ToDecimal());
        Assert.Equal(114.00m, inclusive.GrossTotal.ToDecimal());
        Assert.Equal(100.00m, inclusive.NetUnitCost.ToDecimal());
    }

    [Fact]
    public void PurchaseInvoiceCreate_PartialPayment_SetsStatusAndRemaining()
    {
        var result = PurchaseInvoice.Create(
            "PUR-00001",
            Guid.NewGuid(),
            Now,
            TaxMode.Exclusive,
            TaxRate.Create(10m).Value,
            Money.FromDecimal(40m),
            null,
            Guid.NewGuid(),
            Now,
            [new PurchaseLineDraft(Guid.NewGuid(), 10m, Money.FromDecimal(10m))]);

        Assert.True(result.IsSuccess);
        Assert.Equal(100.00m, result.Value.Subtotal.ToDecimal());
        Assert.Equal(10.00m, result.Value.TaxAmount.ToDecimal());
        Assert.Equal(110.00m, result.Value.TotalAmount.ToDecimal());
        Assert.Equal(70.00m, result.Value.RemainingAmount.ToDecimal());
        Assert.Equal(PaymentStatus.Partial, result.Value.PaymentStatus);
    }

    [Fact]
    public void LedgerValidateBalanced_RejectsUnbalancedEntries()
    {
        var g = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var refId = Guid.NewGuid();

        var unbalanced = new[]
        {
            LedgerEntry.Debit(g, Now, LedgerEntryType.Purchase, "PurchaseInvoice", refId, LedgerAccount.Inventory, Money.FromDecimal(100m), "Inv", userId),
            LedgerEntry.Credit(g, Now, LedgerEntryType.Purchase, "PurchaseInvoice", refId, LedgerAccount.Cash, Money.FromDecimal(90m), "Cash", userId)
        };

        var result = LedgerEntry.ValidateBalanced(unbalanced);
        Assert.True(result.IsFailure);
        Assert.Equal("Ledger.Unbalanced", result.Error.Code);
    }
}
