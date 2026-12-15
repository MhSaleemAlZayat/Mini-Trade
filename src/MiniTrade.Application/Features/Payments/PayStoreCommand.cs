using System.Diagnostics;
using FluentValidation;
using Microsoft.Extensions.Logging;
using MiniTrade.Application.Abstractions.Diagnostics;
using MiniTrade.Application.Abstractions.Persistence;
using MiniTrade.Application.Abstractions.Security;
using MiniTrade.Application.Abstractions.Time;
using MiniTrade.Application.Common;
using MiniTrade.Application.DTOs;
using MiniTrade.Application.Validators;
using MiniTrade.Domain.Common;
using MiniTrade.Domain.Entities;
using MiniTrade.Domain.Enums;
using MiniTrade.Domain.ValueObjects;

namespace MiniTrade.Application.Features.Payments;

public sealed record PayStoreCommand(
    Guid StoreId,
    decimal Amount,
    PaymentMethod Method,
    DateTimeOffset PaidAtUtc,
    Guid? PurchaseInvoiceId = null,
    string? Reference = null,
    string? Notes = null);

public sealed class PayStoreHandler(
    IPaymentRepository payments,
    IPurchaseRepository purchases,
    IStoreRepository stores,
    ILedgerRepository ledger,
    IUnitOfWork unitOfWork,
    ICurrentUserService currentUser,
    IDateTimeProvider clock,
    IAppMetrics metrics,
    IValidator<PayStoreCommand> validator,
    ILogger<PayStoreHandler> logger)
{
    public async Task<Result<PaymentDto>> HandleAsync(PayStoreCommand command, CancellationToken ct)
    {
        var sw = Stopwatch.StartNew();
        var auth = AuthGuard.EnsureAuthenticated(currentUser);
        if (auth.IsFailure) return auth.Error;

        var validation = await validator.ValidateToResultAsync(command, ct);
        if (validation.IsFailure) return validation.Error;

        var store = await stores.GetByIdAsync(command.StoreId, ct);
        if (store is null) return Error.NotFound("Contacts.StoreNotFound", "Store was not found.");

        var amount = Money.FromDecimal(command.Amount);
        if (!amount.IsPositive) return Error.Validation("Payment.AmountInvalid", "Payment amount must be greater than zero.");

        var now = clock.UtcNow;
        var userId = currentUser.UserId!.Value;

        await using var tx = await unitOfWork.BeginTransactionAsync(ct);

        string? linkedInvoiceNumber = null;
        if (command.PurchaseInvoiceId.HasValue)
        {
            var invoice = await purchases.GetByIdAsync(command.PurchaseInvoiceId.Value, ct);
            if (invoice is null || invoice.StoreId != store.Id)
            {
                return Error.NotFound("Purchase.NotFound", "Purchase invoice was not found for this store.");
            }

            var apply = invoice.ApplyPayment(amount);
            if (apply.IsFailure) return apply.Error;
            linkedInvoiceNumber = invoice.InvoiceNumber;
        }
        else
        {
            var unpaidInvoices = await purchases.ListUnpaidByStoreAsync(store.Id, ct);
            var totalOutstandingMinor = unpaidInvoices.Sum(i => i.RemainingAmount.MinorUnits);
            if (amount.MinorUnits > totalOutstandingMinor)
            {
                return Error.Validation("Payment.ExceedsBalance", "Payment exceeds the store's remaining payable balance.");
            }

            var remainingToAllocate = amount.MinorUnits;
            foreach (var invoice in unpaidInvoices)
            {
                if (remainingToAllocate <= 0) break;
                var allocateMinor = Math.Min(remainingToAllocate, invoice.RemainingAmount.MinorUnits);
                if (allocateMinor <= 0) continue;

                var apply = invoice.ApplyPayment(Money.FromMinorUnits(allocateMinor));
                if (apply.IsFailure) return apply.Error;
                remainingToAllocate -= allocateMinor;
            }
        }

        var paymentNumber = await payments.GetNextPaymentNumberAsync(PaymentDirection.ToStore, ct);
        var paymentResult = Payment.CreateToStore(
            paymentNumber,
            store.Id,
            command.PurchaseInvoiceId,
            amount,
            command.Method,
            command.PaidAtUtc,
            command.Reference,
            command.Notes,
            userId,
            now);

        if (paymentResult.IsFailure) return paymentResult.Error;
        var payment = paymentResult.Value;

        var groupId = Guid.NewGuid();
        var desc = linkedInvoiceNumber is null
            ? $"Payment {payment.PaymentNumber} to {store.Name}"
            : $"Payment {payment.PaymentNumber} to {store.Name} ({linkedInvoiceNumber})";

        var ledgerEntries = new List<LedgerEntry>
        {
            LedgerEntry.Debit(
                groupId, payment.PaidAtUtc, LedgerEntryType.PaymentOut,
                "Payment", payment.Id, LedgerAccount.AccountsPayable, amount, desc, userId),
            LedgerEntry.Credit(
                groupId, payment.PaidAtUtc, LedgerEntryType.PaymentOut,
                "Payment", payment.Id, LedgerAccount.Cash, amount, desc, userId)
        };

        var balanceCheck = LedgerEntry.ValidateBalanced(ledgerEntries);
        if (balanceCheck.IsFailure) return balanceCheck.Error;

        await payments.AddAsync(payment, ct);
        await ledger.AddRangeAsync(ledgerEntries, ct);
        await unitOfWork.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        sw.Stop();
        metrics.RecordTransactionPosted("payment", sw.Elapsed.TotalMilliseconds);
        logger.LogInformation(
            "Posted store payment {PaymentNumber} to {StoreId} for {AmountMinor}",
            payment.PaymentNumber,
            store.Id,
            payment.Amount.MinorUnits);

        return new PaymentDto(
            payment.Id,
            payment.PaymentNumber,
            payment.Direction,
            store.Id,
            store.Name,
            payment.PurchaseInvoiceId,
            linkedInvoiceNumber,
            payment.Amount.ToDecimal(),
            payment.Method,
            payment.PaidAtUtc,
            payment.Reference,
            payment.Notes);
    }
}
