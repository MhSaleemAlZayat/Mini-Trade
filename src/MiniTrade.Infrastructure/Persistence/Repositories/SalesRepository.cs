using Microsoft.EntityFrameworkCore;
using MiniTrade.Application.Abstractions.Persistence;
using MiniTrade.Application.DTOs;
using MiniTrade.Domain.Entities;

namespace MiniTrade.Infrastructure.Persistence.Repositories;

internal sealed class SalesRepository(AppDbContext dbContext) : ISalesRepository
{
    public async Task<string> GetNextInvoiceNumberAsync(CancellationToken ct)
    {
        var count = await dbContext.SalesInvoices.CountAsync(ct);
        var next = count + 1;
        while (await dbContext.SalesInvoices.AnyAsync(s => s.InvoiceNumber == $"SAL-{next:D5}", ct))
        {
            next++;
        }

        return $"SAL-{next:D5}";
    }

    public Task<SalesInvoice?> GetByIdAsync(Guid id, CancellationToken ct)
    {
        return dbContext.SalesInvoices
            .Include(s => s.Lines)
            .FirstOrDefaultAsync(s => s.Id == id, ct);
    }

    public async Task<SalesDetailDto?> GetDetailByIdAsync(Guid id, CancellationToken ct)
    {
        var invoice = await dbContext.SalesInvoices
            .AsNoTracking()
            .Include(s => s.Lines)
            .FirstOrDefaultAsync(s => s.Id == id, ct);

        if (invoice is null) return null;

        var client = await dbContext.Clients
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == invoice.ClientId, ct);

        var itemIds = invoice.Lines.Select(l => l.ItemId).Distinct().ToList();
        var itemsLookup = await dbContext.Items
            .AsNoTracking()
            .Where(i => itemIds.Contains(i.Id))
            .ToDictionaryAsync(i => i.Id, ct);

        var lines = invoice.Lines.Select(l =>
        {
            itemsLookup.TryGetValue(l.ItemId, out var it);
            return new SalesLineDto(
                l.Id,
                l.ItemId,
                it?.Sku ?? string.Empty,
                it?.Name ?? string.Empty,
                it?.Unit ?? string.Empty,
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
            invoice.ClientId,
            client?.Name ?? string.Empty,
            client?.Phone,
            client?.Address,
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
            lines);
    }

    public async Task<IReadOnlyList<SalesSummaryDto>> ListAsync(SalesFilter filter, CancellationToken ct)
    {
        var query = dbContext.SalesInvoices.AsNoTracking().AsQueryable();

        if (filter.ClientId.HasValue)
        {
            query = query.Where(s => s.ClientId == filter.ClientId.Value);
        }

        if (filter.FromDateUtc.HasValue)
        {
            query = query.Where(s => s.InvoiceDateUtc >= filter.FromDateUtc.Value);
        }

        if (filter.ToDateUtc.HasValue)
        {
            query = query.Where(s => s.InvoiceDateUtc <= filter.ToDateUtc.Value);
        }

        var invoices = await query.OrderByDescending(s => s.InvoiceDateUtc).ToListAsync(ct);
        var clientIds = invoices.Select(s => s.ClientId).Distinct().ToList();
        var clientNames = await dbContext.Clients
            .AsNoTracking()
            .Where(c => clientIds.Contains(c.Id))
            .ToDictionaryAsync(c => c.Id, c => c.Name, ct);

        IEnumerable<SalesInvoice> filtered = invoices;
        if (filter.Status.HasValue)
        {
            filtered = filtered.Where(s => s.PaymentStatus == filter.Status.Value);
        }

        return filtered.Select(s => new SalesSummaryDto(
            s.Id,
            s.InvoiceNumber,
            s.ClientId,
            clientNames.GetValueOrDefault(s.ClientId, string.Empty),
            s.InvoiceDateUtc,
            s.Subtotal.ToDecimal(),
            s.TaxAmount.ToDecimal(),
            s.TotalAmount.ToDecimal(),
            s.PaidAmount.ToDecimal(),
            s.RemainingAmount.ToDecimal(),
            s.TotalCogs.ToDecimal(),
            s.GrossProfit.ToDecimal(),
            s.PaymentStatus)).ToList();
    }

    public async Task<IReadOnlyList<SalesInvoice>> ListUnpaidByClientAsync(Guid clientId, CancellationToken ct)
    {
        var invoices = await dbContext.SalesInvoices
            .Where(s => s.ClientId == clientId)
            .OrderBy(s => s.InvoiceDateUtc)
            .ToListAsync(ct);

        return invoices.Where(s => s.RemainingAmount.IsPositive).ToList();
    }

    public async Task AddAsync(SalesInvoice invoice, CancellationToken ct)
        => await dbContext.SalesInvoices.AddAsync(invoice, ct);
}
