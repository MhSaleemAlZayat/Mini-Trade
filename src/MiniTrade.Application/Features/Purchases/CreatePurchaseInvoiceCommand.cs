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

namespace MiniTrade.Application.Features.Purchases;

public sealed record CreatePurchaseInvoiceCommand(
    Guid StoreId,
    DateTimeOffset InvoiceDateUtc,
    TaxMode TaxMode,
    decimal TaxRatePercent,
    decimal PaidAmount,
    string? Notes,
    IReadOnlyList<PurchaseLineInputDto> Lines);

public sealed class CreatePurchaseInvoiceHandler(
    IPurchaseRepository purchases,
    IStoreRepository stores,
    IItemRepository items,
    ISettingsRepository settingsRepository,
    ILedgerRepository ledger,
    IUnitOfWork unitOfWork,
    ICurrentUserService currentUser,
    IDateTimeProvider clock,
    IAppMetrics metrics,
    IValidator<CreatePurchaseInvoiceCommand> validator,
    ILogger<CreatePurchaseInvoiceHandler> logger)
{
    public async Task<Result<PurchaseDetailDto>> HandleAsync(CreatePurchaseInvoiceCommand command, CancellationToken ct)
    {
        var sw = Stopwatch.StartNew();
        var auth = AuthGuard.EnsureAuthenticated(currentUser);
        if (auth.IsFailure) return auth.Error;

        var validation = await validator.ValidateToResultAsync(command, ct);
        if (validation.IsFailure) return validation.Error;

        var store = await stores.GetByIdAsync(command.StoreId, ct);
        if (store is null) return Error.NotFound("Contacts.StoreNotFound", "Store was not found.");
        if (!store.IsActive) return Error.Validation("Contacts.StoreInactive", "Cannot create a purchase for a disabled store.");

        var settings = await settingsRepository.GetAsync(ct);
        var effectiveTaxMode = settings is { TaxEnabled: true } ? command.TaxMode : TaxMode.None;
        var rateResult = TaxRate.Create(effectiveTaxMode == TaxMode.None ? 0m : command.TaxRatePercent);
        if (rateResult.IsFailure) return rateResult.Error;

        var loadedItems = new Dictionary<Guid, Item>();
        foreach (var itemId in command.Lines.Select(l => l.ItemId).Distinct())
        {
            var item = await items.GetByIdAsync(itemId, ct);
            if (item is null) return Error.NotFound("Inventory.ItemNotFound", "One or more items were not found.");
            if (!item.IsActive || !item.CanPurchase)
            {
                return Error.Validation("Purchase.ItemNotPurchasable", $"Item '{item.Name}' is inactive or not marked as purchasable.");
            }
            loadedItems[itemId] = item;
        }

        var now = clock.UtcNow;
        var userId = currentUser.UserId!.Value;

        await using var tx = await unitOfWork.BeginTransactionAsync(ct);

        var invoiceNumber = await purchases.GetNextInvoiceNumberAsync(ct);
        var drafts = command.Lines
            .Select(l => new PurchaseLineDraft(l.ItemId, l.Quantity, Money.FromDecimal(l.UnitPrice)))
            .ToList();

        var invoiceResult = PurchaseInvoice.Create(
            invoiceNumber,
            store.Id,
            command.InvoiceDateUtc,
            effectiveTaxMode,
            rateResult.Value,
            Money.FromDecimal(command.PaidAmount),
            command.Notes,
            userId,
            now,
            drafts);

        if (invoiceResult.IsFailure) return invoiceResult.Error;
        var invoice = invoiceResult.Value;

        foreach (var line in invoice.Lines)
        {
            var item = loadedItems[line.ItemId];
            var applyStock = item.ApplyPurchase(line.Quantity, line.NetUnitCost);
            if (applyStock.IsFailure) return applyStock.Error;

            var movement = StockMovement.Create(
                item.Id,
                StockMovementType.Purchase,
                line.Quantity,
                item.QuantityOnHand,
                line.NetUnitCost,
                "PurchaseInvoice",
                invoice.Id,
                invoice.InvoiceNumber,
                invoice.InvoiceDateUtc,
                userId);

            if (movement.IsFailure) return movement.Error;
            await items.AddStockMovementAsync(movement.Value, ct);
        }

        var ledgerEntries = BuildLedgerEntries(invoice, store.Name, userId);
        var balanceCheck = LedgerEntry.ValidateBalanced(ledgerEntries);
        if (balanceCheck.IsFailure) return balanceCheck.Error;

        await purchases.AddAsync(invoice, ct);
        await ledger.AddRangeAsync(ledgerEntries, ct);
        await unitOfWork.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        sw.Stop();
        metrics.RecordTransactionPosted("purchase", sw.Elapsed.TotalMilliseconds);
        logger.LogInformation(
            "Posted purchase {InvoiceNumber} for store {StoreId} totaling {TotalMinor}",
            invoice.InvoiceNumber,
            store.Id,
            invoice.TotalAmount.MinorUnits);

        var lineDtos = invoice.Lines.Select(l =>
        {
            var it = loadedItems[l.ItemId];
            return new PurchaseLineDto(
                l.Id, l.ItemId, it.Sku, it.Name, it.Unit,
                l.Quantity, l.UnitPrice.ToDecimal(),
                l.LineNetTotal.ToDecimal(), l.LineTaxAmount.ToDecimal(), l.LineGrossTotal.ToDecimal());
        }).ToList();

        return new PurchaseDetailDto(
            invoice.Id,
            invoice.InvoiceNumber,
            store.Id,
            store.Name,
            invoice.InvoiceDateUtc,
            invoice.TaxMode,
            invoice.TaxRatePercent,
            invoice.Subtotal.ToDecimal(),
            invoice.TaxAmount.ToDecimal(),
            invoice.TotalAmount.ToDecimal(),
            invoice.PaidAmount.ToDecimal(),
            invoice.RemainingAmount.ToDecimal(),
            invoice.PaymentStatus,
            invoice.Notes,
            lineDtos);
    }

    private static List<LedgerEntry> BuildLedgerEntries(PurchaseInvoice invoice, string storeName, Guid userId)
    {
        var groupId = Guid.NewGuid();
        var desc = $"Purchase {invoice.InvoiceNumber} from {storeName}";
        var entries = new List<LedgerEntry>();

        if (invoice.Subtotal.IsPositive)
        {
            entries.Add(LedgerEntry.Debit(
                groupId, invoice.InvoiceDateUtc, LedgerEntryType.Purchase,
                "PurchaseInvoice", invoice.Id, LedgerAccount.Inventory, invoice.Subtotal, desc, userId));
        }

        if (invoice.TaxAmount.IsPositive)
        {
            entries.Add(LedgerEntry.Debit(
                groupId, invoice.InvoiceDateUtc, LedgerEntryType.Purchase,
                "PurchaseInvoice", invoice.Id, LedgerAccount.TaxInput, invoice.TaxAmount, desc, userId));
        }

        if (invoice.PaidAmount.IsPositive)
        {
            entries.Add(LedgerEntry.Credit(
                groupId, invoice.InvoiceDateUtc, LedgerEntryType.Purchase,
                "PurchaseInvoice", invoice.Id, LedgerAccount.Cash, invoice.PaidAmount, desc, userId));
        }

        if (invoice.RemainingAmount.IsPositive)
        {
            entries.Add(LedgerEntry.Credit(
                groupId, invoice.InvoiceDateUtc, LedgerEntryType.Purchase,
                "PurchaseInvoice", invoice.Id, LedgerAccount.AccountsPayable, invoice.RemainingAmount, desc, userId));
        }

        return entries;
    }
}
