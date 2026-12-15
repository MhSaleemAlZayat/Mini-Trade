using MiniTrade.Domain.Common;
using MiniTrade.Domain.Enums;
using MiniTrade.Domain.ValueObjects;

namespace MiniTrade.Domain.Entities;

/// <summary>
/// Posted sales invoice to a Client supporting cash, partial, or credit payment, optional VAT, and exact COGS capture.
/// </summary>
public sealed class SalesInvoice : Entity<Guid>
{
    private readonly List<SalesLine> _lines = [];

    private SalesInvoice()
    {
    }

    private SalesInvoice(
        Guid id,
        string invoiceNumber,
        Guid clientId,
        DateTimeOffset invoiceDateUtc,
        TaxMode taxMode,
        decimal taxRatePercent,
        Money subtotal,
        Money taxAmount,
        Money totalAmount,
        Money paidAmount,
        Money totalCogs,
        string? notes,
        Guid createdByUserId,
        DateTimeOffset createdAtUtc,
        IEnumerable<SalesLine> lines) : base(id)
    {
        InvoiceNumber = invoiceNumber;
        ClientId = clientId;
        InvoiceDateUtc = invoiceDateUtc;
        TaxMode = taxMode;
        TaxRatePercent = taxRatePercent;
        Subtotal = subtotal;
        TaxAmount = taxAmount;
        TotalAmount = totalAmount;
        PaidAmount = paidAmount;
        TotalCogs = totalCogs;
        Notes = notes;
        CreatedByUserId = createdByUserId;
        CreatedAtUtc = createdAtUtc;
        _lines.AddRange(lines);
    }

    public string InvoiceNumber { get; private set; } = string.Empty;
    public Guid ClientId { get; private set; }
    public DateTimeOffset InvoiceDateUtc { get; private set; }
    public TaxMode TaxMode { get; private set; }
    public decimal TaxRatePercent { get; private set; }
    public Money Subtotal { get; private set; }
    public Money TaxAmount { get; private set; }
    public Money TotalAmount { get; private set; }
    public Money PaidAmount { get; private set; }
    public Money TotalCogs { get; private set; }
    public string? Notes { get; private set; }
    public Guid CreatedByUserId { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }

    public IReadOnlyCollection<SalesLine> Lines => _lines.AsReadOnly();
    public Money RemainingAmount => TotalAmount - PaidAmount;
    public Money GrossProfit => Subtotal - TotalCogs;

    public PaymentStatus PaymentStatus =>
        RemainingAmount.IsZero ? PaymentStatus.Paid
        : PaidAmount.IsZero ? PaymentStatus.Unpaid
        : PaymentStatus.Partial;

    public static Result<SalesInvoice> Create(
        string invoiceNumber,
        Guid clientId,
        DateTimeOffset invoiceDateUtc,
        TaxMode taxMode,
        TaxRate taxRate,
        Money paidAmount,
        string? notes,
        Guid createdByUserId,
        DateTimeOffset createdAtUtc,
        IReadOnlyList<SalesLineDraft> draftLines)
    {
        if (string.IsNullOrWhiteSpace(invoiceNumber))
        {
            return Error.Validation("Sales.InvoiceNumberRequired", "Invoice number is required.");
        }

        if (draftLines.Count == 0)
        {
            return Error.Validation("Sales.LinesRequired", "At least one line item is required.");
        }

        var effectiveRate = taxMode == TaxMode.None ? TaxRate.Zero : taxRate;
        var invoiceId = Guid.NewGuid();
        var lines = new List<SalesLine>(draftLines.Count);
        var subtotal = Money.Zero;
        var taxTotal = Money.Zero;
        var grandTotal = Money.Zero;
        var totalCogs = Money.Zero;

        foreach (var draft in draftLines)
        {
            if (draft.Quantity <= 0m || draft.UnitPrice.IsNegative || draft.UnitCostAtSale.IsNegative)
            {
                return Error.Validation("Sales.InvalidLine", "Each line requires Quantity > 0 and Unit Price >= 0.");
            }

            var roundedQty = Math.Round(draft.Quantity, 4, MidpointRounding.AwayFromZero);
            var breakdown = TaxCalculator.CalculateLine(roundedQty, draft.UnitPrice, taxMode, effectiveRate);
            var lineCogs = Money.FromDecimal(roundedQty * draft.UnitCostAtSale.ToDecimal());

            lines.Add(new SalesLine(
                Guid.NewGuid(),
                invoiceId,
                draft.ItemId,
                roundedQty,
                draft.UnitPrice,
                draft.UnitCostAtSale,
                breakdown.NetTotal,
                breakdown.TaxAmount,
                breakdown.GrossTotal,
                lineCogs));

            subtotal += breakdown.NetTotal;
            taxTotal += breakdown.TaxAmount;
            grandTotal += breakdown.GrossTotal;
            totalCogs += lineCogs;
        }

        if (paidAmount.IsNegative || paidAmount > grandTotal)
        {
            return Error.Validation("Sales.PaidAmountInvalid", "Paid amount must be between 0 and the invoice total.");
        }

        return new SalesInvoice(
            invoiceId,
            invoiceNumber.Trim(),
            clientId,
            invoiceDateUtc,
            taxMode,
            effectiveRate.Percent,
            subtotal,
            taxTotal,
            grandTotal,
            paidAmount,
            totalCogs,
            string.IsNullOrWhiteSpace(notes) ? null : notes.Trim(),
            createdByUserId,
            createdAtUtc,
            lines);
    }

    public Result ApplyPayment(Money amount)
    {
        if (!amount.IsPositive)
        {
            return Error.Validation("Payment.AmountInvalid", "Payment amount must be greater than zero.");
        }

        if (amount > RemainingAmount)
        {
            return Error.Validation("Payment.ExceedsBalance", "Payment exceeds the remaining invoice balance.");
        }

        PaidAmount += amount;
        return Result.Success();
    }
}

public sealed record SalesLineDraft(Guid ItemId, decimal Quantity, Money UnitPrice, Money UnitCostAtSale);

public sealed class SalesLine : Entity<Guid>
{
    private SalesLine()
    {
    }

    internal SalesLine(
        Guid id,
        Guid salesInvoiceId,
        Guid itemId,
        decimal quantity,
        Money unitPrice,
        Money unitCostAtSale,
        Money lineNetTotal,
        Money lineTaxAmount,
        Money lineGrossTotal,
        Money lineCogs) : base(id)
    {
        SalesInvoiceId = salesInvoiceId;
        ItemId = itemId;
        Quantity = quantity;
        UnitPrice = unitPrice;
        UnitCostAtSale = unitCostAtSale;
        LineNetTotal = lineNetTotal;
        LineTaxAmount = lineTaxAmount;
        LineGrossTotal = lineGrossTotal;
        LineCogs = lineCogs;
    }

    public Guid SalesInvoiceId { get; private set; }
    public Guid ItemId { get; private set; }
    public decimal Quantity { get; private set; }
    public Money UnitPrice { get; private set; }
    public Money UnitCostAtSale { get; private set; }
    public Money LineNetTotal { get; private set; }
    public Money LineTaxAmount { get; private set; }
    public Money LineGrossTotal { get; private set; }
    public Money LineCogs { get; private set; }
}
