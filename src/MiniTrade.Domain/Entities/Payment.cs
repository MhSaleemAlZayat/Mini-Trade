using MiniTrade.Domain.Common;
using MiniTrade.Domain.Enums;
using MiniTrade.Domain.ValueObjects;

namespace MiniTrade.Domain.Entities;

/// <summary>
/// Immutable settlement payment to a Store (Payable) or from a Client (Receivable).
/// </summary>
public sealed class Payment : Entity<Guid>
{
    private Payment()
    {
    }

    private Payment(
        Guid id,
        string paymentNumber,
        PaymentDirection direction,
        Guid? storeId,
        Guid? clientId,
        Guid? purchaseInvoiceId,
        Guid? salesInvoiceId,
        Money amount,
        PaymentMethod method,
        DateTimeOffset paidAtUtc,
        string? reference,
        string? notes,
        Guid createdByUserId,
        DateTimeOffset createdAtUtc) : base(id)
    {
        PaymentNumber = paymentNumber;
        Direction = direction;
        StoreId = storeId;
        ClientId = clientId;
        PurchaseInvoiceId = purchaseInvoiceId;
        SalesInvoiceId = salesInvoiceId;
        Amount = amount;
        Method = method;
        PaidAtUtc = paidAtUtc;
        Reference = reference;
        Notes = notes;
        CreatedByUserId = createdByUserId;
        CreatedAtUtc = createdAtUtc;
    }

    public string PaymentNumber { get; private set; } = string.Empty;
    public PaymentDirection Direction { get; private set; }
    public Guid? StoreId { get; private set; }
    public Guid? ClientId { get; private set; }
    public Guid? PurchaseInvoiceId { get; private set; }
    public Guid? SalesInvoiceId { get; private set; }
    public Money Amount { get; private set; }
    public PaymentMethod Method { get; private set; }
    public DateTimeOffset PaidAtUtc { get; private set; }
    public string? Reference { get; private set; }
    public string? Notes { get; private set; }
    public Guid CreatedByUserId { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }

    public static Result<Payment> CreateToStore(
        string paymentNumber,
        Guid storeId,
        Guid? purchaseInvoiceId,
        Money amount,
        PaymentMethod method,
        DateTimeOffset paidAtUtc,
        string? reference,
        string? notes,
        Guid createdByUserId,
        DateTimeOffset createdAtUtc)
    {
        var common = ValidateCommon(paymentNumber, amount, reference, notes);
        if (common.IsFailure) return common.Error;

        if (storeId == Guid.Empty)
        {
            return Error.Validation("Contacts.StoreNotFound", "Store is required.");
        }

        return new Payment(
            Guid.NewGuid(),
            paymentNumber.Trim(),
            PaymentDirection.ToStore,
            storeId,
            null,
            purchaseInvoiceId,
            null,
            amount,
            method,
            paidAtUtc,
            string.IsNullOrWhiteSpace(reference) ? null : reference.Trim(),
            string.IsNullOrWhiteSpace(notes) ? null : notes.Trim(),
            createdByUserId,
            createdAtUtc);
    }

    public static Result<Payment> CreateFromClient(
        string paymentNumber,
        Guid clientId,
        Guid? salesInvoiceId,
        Money amount,
        PaymentMethod method,
        DateTimeOffset paidAtUtc,
        string? reference,
        string? notes,
        Guid createdByUserId,
        DateTimeOffset createdAtUtc)
    {
        var common = ValidateCommon(paymentNumber, amount, reference, notes);
        if (common.IsFailure) return common.Error;

        if (clientId == Guid.Empty)
        {
            return Error.Validation("Contacts.ClientNotFound", "Client is required.");
        }

        return new Payment(
            Guid.NewGuid(),
            paymentNumber.Trim(),
            PaymentDirection.FromClient,
            null,
            clientId,
            null,
            salesInvoiceId,
            amount,
            method,
            paidAtUtc,
            string.IsNullOrWhiteSpace(reference) ? null : reference.Trim(),
            string.IsNullOrWhiteSpace(notes) ? null : notes.Trim(),
            createdByUserId,
            createdAtUtc);
    }

    private static Result ValidateCommon(string paymentNumber, Money amount, string? reference, string? notes)
    {
        if (string.IsNullOrWhiteSpace(paymentNumber))
        {
            return Error.Validation("Payment.NumberRequired", "Payment number is required.");
        }

        if (!amount.IsPositive)
        {
            return Error.Validation("Payment.AmountInvalid", "Payment amount must be greater than zero.");
        }

        if (reference is not null && reference.Trim().Length > 80)
        {
            return Error.Validation("Payment.ReferenceInvalid", "Reference must not exceed 80 characters.");
        }

        if (notes is not null && notes.Trim().Length > 500)
        {
            return Error.Validation("Payment.NotesInvalid", "Notes must not exceed 500 characters.");
        }

        return Result.Success();
    }
}
