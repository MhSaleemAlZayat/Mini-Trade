using Microsoft.EntityFrameworkCore;
using MiniTrade.Application.Abstractions.Persistence;
using MiniTrade.Application.DTOs;
using MiniTrade.Domain.Entities;

namespace MiniTrade.Infrastructure.Persistence.Repositories;

internal sealed class PurchaseRepository(AppDbContext dbContext) : IPurchaseRepository
{
    public async Task<string> GetNextInvoiceNumberAsync(CancellationToken ct)
    {
        var count = await dbContext.PurchaseInvoices.CountAsync(ct);
        var next = count + 1;
        while (await dbContext.PurchaseInvoices.AnyAsync(p => p.InvoiceNumber == $"PUR-{next:D5}", ct))
        {
            next++;
        }

        return $"PUR-{next:D5}";
    }

    public Task<PurchaseInvoice?> GetByIdAsync(Guid id, CancellationToken ct)
    {
        return dbContext.PurchaseInvoices
            .Include(p => p.Lines)
            .FirstOrDefaultAsync(p => p.Id == id, ct);
    }

    public async Task<PurchaseDetailDto?> GetDetailByIdAsync(Guid id, CancellationToken ct)
    {
        var invoice = await dbContext.PurchaseInvoices
            .AsNoTracking()
            .Include(p => p.Lines)
            .FirstOrDefaultAsync(p => p.Id == id, ct);

        if (invoice is null) return null;

        var storeName = await dbContext.Stores
            .AsNoTracking()
            .Where(s => s.Id == invoice.StoreId)
            .Select(s => s.Name)
            .FirstOrDefaultAsync(ct) ?? string.Empty;

        var itemIds = invoice.Lines.Select(l => l.ItemId).Distinct().ToList();
        var itemsLookup = await dbContext.Items
            .AsNoTracking()
            .Where(i => itemIds.Contains(i.Id))
            .ToDictionaryAsync(i => i.Id, ct);

        var lines = invoice.Lines.Select(l =>
        {
            itemsLookup.TryGetValue(l.ItemId, out var it);
            return new PurchaseLineDto(
                l.Id,
                l.ItemId,
                it?.Sku ?? string.Empty,
                it?.Name ?? string.Empty,
                it?.Unit ?? string.Empty,
                l.Quantity,
                l.UnitPrice.ToDecimal(),
                l.LineNetTotal.ToDecimal(),
                l.LineTaxAmount.ToDecimal(),
                l.LineGrossTotal.ToDecimal());
        }).ToList();

        return new PurchaseDetailDto(
            invoice.Id,
            invoice.InvoiceNumber,
            invoice.StoreId,
            storeName,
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
            lines);
    }

    public async Task<IReadOnlyList<PurchaseSummaryDto>> ListAsync(PurchaseFilter filter, CancellationToken ct)
    {
        var query = dbContext.PurchaseInvoices.AsNoTracking().AsQueryable();

        if (filter.StoreId.HasValue)
        {
            query = query.Where(p => p.StoreId == filter.StoreId.Value);
        }

        if (filter.FromDateUtc.HasValue)
        {
            query = query.Where(p => p.InvoiceDateUtc >= filter.FromDateUtc.Value);
        }

        if (filter.ToDateUtc.HasValue)
        {
            query = query.Where(p => p.InvoiceDateUtc <= filter.ToDateUtc.Value);
        }

        var invoices = await query.OrderByDescending(p => p.InvoiceDateUtc).ToListAsync(ct);
        var storeIds = invoices.Select(p => p.StoreId).Distinct().ToList();
        var storeNames = await dbContext.Stores
            .AsNoTracking()
            .Where(s => storeIds.Contains(s.Id))
            .ToDictionaryAsync(s => s.Id, s => s.Name, ct);

        IEnumerable<PurchaseInvoice> filtered = invoices;
        if (filter.Status.HasValue)
        {
            filtered = filtered.Where(p => p.PaymentStatus == filter.Status.Value);
        }

        return filtered.Select(p => new PurchaseSummaryDto(
            p.Id,
            p.InvoiceNumber,
            p.StoreId,
            storeNames.GetValueOrDefault(p.StoreId, string.Empty),
            p.InvoiceDateUtc,
            p.Subtotal.ToDecimal(),
            p.TaxAmount.ToDecimal(),
            p.TotalAmount.ToDecimal(),
            p.PaidAmount.ToDecimal(),
            p.RemainingAmount.ToDecimal(),
            p.PaymentStatus)).ToList();
    }

    public async Task<IReadOnlyList<PurchaseInvoice>> ListUnpaidByStoreAsync(Guid storeId, CancellationToken ct)
    {
        var invoices = await dbContext.PurchaseInvoices
            .Where(p => p.StoreId == storeId)
            .OrderBy(p => p.InvoiceDateUtc)
            .ToListAsync(ct);

        return invoices.Where(p => p.RemainingAmount.IsPositive).ToList();
    }

    public async Task AddAsync(PurchaseInvoice invoice, CancellationToken ct)
        => await dbContext.PurchaseInvoices.AddAsync(invoice, ct);
}

internal sealed class LedgerRepository(AppDbContext dbContext) : ILedgerRepository
{
    public async Task AddRangeAsync(IEnumerable<LedgerEntry> entries, CancellationToken ct)
        => await dbContext.LedgerEntries.AddRangeAsync(entries, ct);

    public async Task<IReadOnlyList<LedgerEntryDto>> QueryAsync(LedgerFilter filter, CancellationToken ct)
    {
        var query = dbContext.LedgerEntries.AsNoTracking().AsQueryable();

        if (filter.FromDateUtc.HasValue)
        {
            query = query.Where(e => e.OccurredAtUtc >= filter.FromDateUtc.Value);
        }

        if (filter.ToDateUtc.HasValue)
        {
            query = query.Where(e => e.OccurredAtUtc <= filter.ToDateUtc.Value);
        }

        if (filter.Account.HasValue)
        {
            query = query.Where(e => e.Account == filter.Account.Value);
        }

        if (filter.EntryType.HasValue)
        {
            query = query.Where(e => e.EntryType == filter.EntryType.Value);
        }

        var entries = await query.OrderByDescending(e => e.OccurredAtUtc).ToListAsync(ct);
        return entries.Select(e => new LedgerEntryDto(
            e.Id,
            e.TransactionGroupId,
            e.OccurredAtUtc,
            e.EntryType,
            e.ReferenceType,
            e.ReferenceId,
            e.Account,
            e.DebitAmount.ToDecimal(),
            e.CreditAmount.ToDecimal(),
            e.Description)).ToList();
    }
}
