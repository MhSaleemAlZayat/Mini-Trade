using MiniTrade.Domain.Common;
using MiniTrade.Domain.Enums;
using MiniTrade.Domain.ValueObjects;

namespace MiniTrade.Domain.Entities;

/// <summary>
/// Posted purchase invoice from a Store supporting cash, partial, or credit payment and optional VAT.
/// </summary>
public sealed class PurchaseInvoice : Entity<Guid>
{
    private readonly List<PurchaseLine> _lines = [];

    private PurchaseInvoice()
    {
    }

    private PurchaseInvoice(
        Guid id,
        string invoiceNumber,
        Guid storeId,
        DateTimeOffset invoiceDateUtc,
        TaxMode taxMode,
        decimal taxRatePercent,
        Money subtotal,
        Money taxAmount,
        Money totalAmount,
        Money paidAmount,
        string? notes,
        Guid createdByUserId,
        DateTimeOffset createdAtUtc,
        IEnumerable<PurchaseLine> lines) : base(id)
    {
        InvoiceNumber = invoiceNumber;
        StoreId = storeId;
        InvoiceDateUtc = invoiceDateUtc;
        TaxMode = taxMode;
        TaxRatePercent = taxRatePercent;
        Subtotal = subtotal;
        TaxAmount = taxAmount;
        TotalAmount = totalAmount;
        PaidAmount = paidAmount;
        Notes = notes;
        CreatedByUserId = createdByUserId;
        CreatedAtUtc = createdAtUtc;
        _lines.AddRange(lines);
    }

    public string InvoiceNumber { get; private set; } = string.Empty;
    public Guid StoreId { get; private set; }
    public DateTimeOffset InvoiceDateUtc { get; private set; }
    public TaxMode TaxMode { get; private set; }
    public decimal TaxRatePercent { get; private set; }
    public Money Subtotal { get; private set; }
    public Money TaxAmount { get; private set; }
    public Money TotalAmount { get; private set; }
    public Money PaidAmount { get; private set; }
    public string? Notes { get; private set; }
    public Guid CreatedByUserId { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }

    public IReadOnlyCollection<PurchaseLine> Lines => _lines.AsReadOnly();
    public Money RemainingAmount => TotalAmount - PaidAmount;

    public PaymentStatus PaymentStatus =>
        RemainingAmount.IsZero ? PaymentStatus.Paid
        : PaidAmount.IsZero ? PaymentStatus.Unpaid
        : PaymentStatus.Partial;

    public static Result<PurchaseInvoice> Create(
        string invoiceNumber,
        Guid storeId,
        DateTimeOffset invoiceDateUtc,
        TaxMode taxMode,
        TaxRate taxRate,
        Money paidAmount,
        string? notes,
        Guid createdByUserId,
        DateTimeOffset createdAtUtc,
        IReadOnlyList<PurchaseLineDraft> draftLines)
    {
        if (string.IsNullOrWhiteSpace(invoiceNumber))
        {
            return Error.Validation("Purchase.InvoiceNumberRequired", "Invoice number is required.");
        }

        if (draftLines.Count == 0)
        {
            return Error.Validation("Purchase.LinesRequired", "At least one line item is required.");
        }

        var effectiveRate = taxMode == TaxMode.None ? TaxRate.Zero : taxRate;
        var invoiceId = Guid.NewGuid();
        var lines = new List<PurchaseLine>(draftLines.Count);
        var subtotal = Money.Zero;
        var taxTotal = Money.Zero;
        var grandTotal = Money.Zero;

        foreach (var draft in draftLines)
        {
            if (draft.Quantity <= 0m || draft.UnitPrice.IsNegative)
            {
                return Error.Validation("Purchase.InvalidLine", "Each line requires Quantity > 0 and Unit Price >= 0.");
            }

            var breakdown = TaxCalculator.CalculateLine(draft.Quantity, draft.UnitPrice, taxMode, effectiveRate);
            lines.Add(new PurchaseLine(
                Guid.NewGuid(),
                invoiceId,
                draft.ItemId,
                Math.Round(draft.Quantity, 4, MidpointRounding.AwayFromZero),
                draft.UnitPrice,
                breakdown.NetUnitCost,
                breakdown.NetTotal,
                breakdown.TaxAmount,
                breakdown.GrossTotal));

            subtotal += breakdown.NetTotal;
            taxTotal += breakdown.TaxAmount;
            grandTotal += breakdown.GrossTotal;
        }

        if (paidAmount.IsNegative || paidAmount > grandTotal)
        {
            return Error.Validation("Purchase.PaidAmountInvalid", "Paid amount must be between 0 and the invoice total.");
        }

        return new PurchaseInvoice(
            invoiceId,
            invoiceNumber.Trim(),
            storeId,
            invoiceDateUtc,
            taxMode,
            effectiveRate.Percent,
            subtotal,
            taxTotal,
            grandTotal,
            paidAmount,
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

public sealed record PurchaseLineDraft(Guid ItemId, decimal Quantity, Money UnitPrice);

public sealed class PurchaseLine : Entity<Guid>
{
    private PurchaseLine()
    {
    }

    internal PurchaseLine(
        Guid id,
        Guid purchaseInvoiceId,
        Guid itemId,
        decimal quantity,
        Money unitPrice,
        Money netUnitCost,
        Money lineNetTotal,
        Money lineTaxAmount,
        Money lineGrossTotal) : base(id)
    {
        PurchaseInvoiceId = purchaseInvoiceId;
        ItemId = itemId;
        Quantity = quantity;
        UnitPrice = unitPrice;
        NetUnitCost = netUnitCost;
        LineNetTotal = lineNetTotal;
        LineTaxAmount = lineTaxAmount;
        LineGrossTotal = lineGrossTotal;
    }

    public Guid PurchaseInvoiceId { get; private set; }
    public Guid ItemId { get; private set; }
    public decimal Quantity { get; private set; }
    public Money UnitPrice { get; private set; }
    public Money NetUnitCost { get; private set; }
    public Money LineNetTotal { get; private set; }
    public Money LineTaxAmount { get; private set; }
    public Money LineGrossTotal { get; private set; }
}
