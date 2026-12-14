using MiniTrade.Domain.Enums;
using MiniTrade.Domain.ValueObjects;

namespace MiniTrade.Domain.Common;

public readonly record struct LineTaxBreakdown(
    Money NetTotal,
    Money TaxAmount,
    Money GrossTotal,
    Money NetUnitCost);

/// <summary>
/// Deterministic tax &amp; net-cost calculation supporting None, Exclusive, and Inclusive VAT modes.
/// </summary>
public static class TaxCalculator
{
    public static LineTaxBreakdown CalculateLine(
        decimal quantity,
        Money unitPrice,
        TaxMode taxMode,
        TaxRate taxRate)
    {
        if (taxMode == TaxMode.None || taxRate.Percent == 0m)
        {
            var net = Money.FromDecimal(quantity * unitPrice.ToDecimal());
            return new LineTaxBreakdown(net, Money.Zero, net, unitPrice);
        }

        if (taxMode == TaxMode.Exclusive)
        {
            var net = Money.FromDecimal(quantity * unitPrice.ToDecimal());
            var tax = Money.FromDecimal(net.ToDecimal() * (taxRate.Percent / 100m));
            var gross = net + tax;
            return new LineTaxBreakdown(net, tax, gross, unitPrice);
        }

        // Inclusive: unitPrice includes tax
        var grossTotal = Money.FromDecimal(quantity * unitPrice.ToDecimal());
        var divisor = 1m + (taxRate.Percent / 100m);
        var netTotal = Money.FromDecimal(grossTotal.ToDecimal() / divisor);
        var taxAmount = grossTotal - netTotal;
        var netUnitCost = quantity > 0m
            ? Money.FromDecimal(netTotal.ToDecimal() / quantity)
            : Money.Zero;

        return new LineTaxBreakdown(netTotal, taxAmount, grossTotal, netUnitCost);
    }
}
