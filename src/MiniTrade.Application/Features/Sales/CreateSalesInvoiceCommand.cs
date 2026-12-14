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

namespace MiniTrade.Application.Features.Sales;

public sealed record CreateSalesInvoiceCommand(
    Guid ClientId,
    DateTimeOffset InvoiceDateUtc,
    TaxMode TaxMode,
    decimal TaxRatePercent,
    decimal PaidAmount,
    string? Notes,
    IReadOnlyList<SalesLineInputDto> Lines);

public sealed class CreateSalesInvoiceHandler(
    ISalesRepository sales,
    IClientRepository clients,
    IItemRepository items,
    ISettingsRepository settingsRepository,
    ILedgerRepository ledger,
    IUnitOfWork unitOfWork,
    ICurrentUserService currentUser,
    IDateTimeProvider clock,
    IAppMetrics metrics,
    IValidator<CreateSalesInvoiceCommand> validator,
    ILogger<CreateSalesInvoiceHandler> logger)
{
    public async Task<Result<SalesDetailDto>> HandleAsync(CreateSalesInvoiceCommand command, CancellationToken ct)
    {
        var sw = Stopwatch.StartNew();
        var auth = AuthGuard.EnsureAuthenticated(currentUser);
        if (auth.IsFailure) return auth.Error;

        var validation = await validator.ValidateToResultAsync(command, ct);
        if (validation.IsFailure) return validation.Error;

        var client = await clients.GetByIdAsync(command.ClientId, ct);
        if (client is null) return Error.NotFound("Contacts.ClientNotFound", "Client was not found.");
        if (!client.IsActive) return Error.Validation("Contacts.ClientInactive", "Cannot create a sale for a disabled client.");

        var settings = await settingsRepository.GetAsync(ct);
        var effectiveTaxMode = settings is { TaxEnabled: true } ? command.TaxMode : TaxMode.None;
        var rateResult = TaxRate.Create(effectiveTaxMode == TaxMode.None ? 0m : command.TaxRatePercent);
        if (rateResult.IsFailure) return rateResult.Error;

        // Load all referenced items and validate sellability & cumulative stock across duplicate lines.
        var loadedItems = new Dictionary<Guid, Item>();
        var requestedByItem = command.Lines
            .GroupBy(l => l.ItemId)
            .Select(g => (ItemId: g.Key, TotalQty: g.Sum(x => Math.Round(x.Quantity, 4, MidpointRounding.AwayFromZero))))
            .ToList();

        foreach (var (itemId, totalQty) in requestedByItem)
        {
            var item = await items.GetByIdAsync(itemId, ct);
            if (item is null) return Error.NotFound("Inventory.ItemNotFound", "One or more items were not found.");
            if (!item.IsActive || !item.CanSell)
            {
                return Error.Validation("Sales.ItemNotSellable", $"Item '{item.Name}' is inactive or not marked as sellable.");
            }

            if (item.QuantityOnHand < totalQty)
            {
                return Error.Validation(
                    "Inventory.InsufficientStock",
                    $"Insufficient stock for item '{item.Name}'. Available: {item.QuantityOnHand}, requested: {totalQty}.");
            }

            loadedItems[itemId] = item;
        }

        var now = clock.UtcNow;
        var userId = currentUser.UserId!.Value;

        await using var tx = await unitOfWork.BeginTransactionAsync(ct);

        var invoiceNumber = await sales.GetNextInvoiceNumberAsync(ct);
        var drafts = command.Lines
            .Select(l =>
            {
                var it = loadedItems[l.ItemId];
                return new SalesLineDraft(l.ItemId, l.Quantity, Money.FromDecimal(l.UnitPrice), it.AvgUnitCost);
            })
            .ToList();

        var invoiceResult = SalesInvoice.Create(
            invoiceNumber,
            client.Id,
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
            var consumeResult = item.ConsumeStock(line.Quantity);
            if (consumeResult.IsFailure) return consumeResult.Error;

            var movement = StockMovement.Create(
                item.Id,
                StockMovementType.Sale,
                -line.Quantity,
                item.QuantityOnHand,
                line.UnitCostAtSale,
                "SalesInvoice",
                invoice.Id,
                invoice.InvoiceNumber,
                invoice.InvoiceDateUtc,
                userId);

            if (movement.IsFailure) return movement.Error;
            await items.AddStockMovementAsync(movement.Value, ct);
        }

        var ledgerEntries = BuildLedgerEntries(invoice, client.Name, userId);
        var balanceCheck = LedgerEntry.ValidateBalanced(ledgerEntries);
        if (balanceCheck.IsFailure) return balanceCheck.Error;

        await sales.AddAsync(invoice, ct);
        await ledger.AddRangeAsync(ledgerEntries, ct);
        await unitOfWork.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        sw.Stop();
        metrics.RecordTransactionPosted("sale", sw.Elapsed.TotalMilliseconds);
        logger.LogInformation(
            "Posted sale {InvoiceNumber} for client {ClientId} totaling {TotalMinor} (COGS {CogsMinor})",
            invoice.InvoiceNumber,
            client.Id,
            invoice.TotalAmount.MinorUnits,
            invoice.TotalCogs.MinorUnits);

        var lineDtos = invoice.Lines.Select(l =>
        {
            var it = loadedItems[l.ItemId];
            return new SalesLineDto(
                l.Id,
                l.ItemId,
                it.Sku,
                it.Name,
                it.Unit,
                l.Quantity,
                l.UnitPrice.ToDecimal(),
                l.UnitCostAtSale.ToDecimal(),
                l.LineNetTotal.ToDecimal(),
                l.LineTaxAmount.ToDecimal(),
                l.LineGrossTotal.ToDecimal(),
                l.LineCogs.ToDecimal());
        }).ToList();

        return new SalesDetailDto(
            invoice.Id,
            invoice.InvoiceNumber,
            client.Id,
            client.Name,
            client.Phone,
            client.Address,
            invoice.InvoiceDateUtc,
            invoice.TaxMode,
            invoice.TaxRatePercent,
            invoice.Subtotal.ToDecimal(),
            invoice.TaxAmount.ToDecimal(),
            invoice.TotalAmount.ToDecimal(),
            invoice.PaidAmount.ToDecimal(),
            invoice.RemainingAmount.ToDecimal(),
            invoice.TotalCogs.ToDecimal(),
            invoice.GrossProfit.ToDecimal(),
            invoice.PaymentStatus,
            invoice.Notes,
            lineDtos);
    }

    private static List<LedgerEntry> BuildLedgerEntries(SalesInvoice invoice, string clientName, Guid userId)
    {
        var entries = new List<LedgerEntry>();
        var revenueGroupId = Guid.NewGuid();
        var desc = $"Sale {invoice.InvoiceNumber} to {clientName}";

        if (invoice.PaidAmount.IsPositive)
        {
            entries.Add(LedgerEntry.Debit(
                revenueGroupId, invoice.InvoiceDateUtc, LedgerEntryType.Sale,
                "SalesInvoice", invoice.Id, LedgerAccount.Cash, invoice.PaidAmount, desc, userId));
        }

        if (invoice.RemainingAmount.IsPositive)
        {
            entries.Add(LedgerEntry.Debit(
                revenueGroupId, invoice.InvoiceDateUtc, LedgerEntryType.Sale,
                "SalesInvoice", invoice.Id, LedgerAccount.AccountsReceivable, invoice.RemainingAmount, desc, userId));
        }

        if (invoice.Subtotal.IsPositive)
        {
            entries.Add(LedgerEntry.Credit(
                revenueGroupId, invoice.InvoiceDateUtc, LedgerEntryType.Sale,
                "SalesInvoice", invoice.Id, LedgerAccount.SalesRevenue, invoice.Subtotal, desc, userId));
        }

        if (invoice.TaxAmount.IsPositive)
        {
            entries.Add(LedgerEntry.Credit(
                revenueGroupId, invoice.InvoiceDateUtc, LedgerEntryType.Sale,
                "SalesInvoice", invoice.Id, LedgerAccount.TaxOutput, invoice.TaxAmount, desc, userId));
        }

        if (invoice.TotalCogs.IsPositive)
        {
            var cogsGroupId = Guid.NewGuid();
            var cogsDesc = $"COGS for sale {invoice.InvoiceNumber}";
            entries.Add(LedgerEntry.Debit(
                cogsGroupId, invoice.InvoiceDateUtc, LedgerEntryType.Sale,
                "SalesInvoice", invoice.Id, LedgerAccount.COGS, invoice.TotalCogs, cogsDesc, userId));
            entries.Add(LedgerEntry.Credit(
                cogsGroupId, invoice.InvoiceDateUtc, LedgerEntryType.Sale,
                "SalesInvoice", invoice.Id, LedgerAccount.Inventory, invoice.TotalCogs, cogsDesc, userId));
        }

        return entries;
    }
}
