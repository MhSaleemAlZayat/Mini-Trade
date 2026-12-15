using Microsoft.EntityFrameworkCore;
using MiniTrade.Application.Abstractions.Persistence;
using MiniTrade.Application.DTOs;
using MiniTrade.Domain.Entities;

namespace MiniTrade.Infrastructure.Persistence.Repositories;

internal sealed class StoreRepository(AppDbContext dbContext) : IStoreRepository
{
    public Task<Store?> GetByIdAsync(Guid id, CancellationToken ct)
        => dbContext.Stores.FirstOrDefaultAsync(s => s.Id == id, ct);

    public Task<Store?> GetByNormalizedNameAsync(string normalizedName, CancellationToken ct)
        => dbContext.Stores.FirstOrDefaultAsync(s => s.NormalizedName == normalizedName, ct);

    public async Task<IReadOnlyList<ContactSummaryDto>> ListSummariesAsync(string? search, bool includeInactive, CancellationToken ct)
    {
        var query = dbContext.Stores.AsNoTracking();
        if (!includeInactive)
        {
            query = query.Where(s => s.IsActive);
        }

        var list = await query.OrderBy(s => s.Name).ToListAsync(ct);
        IEnumerable<Store> filtered = list;
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            filtered = filtered.Where(s =>
                s.Name.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                (s.Phone?.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false));
        }

        var stores = filtered.ToList();
        var storeIds = stores.Select(s => s.Id).ToList();
        var invoices = storeIds.Count == 0
            ? []
            : await dbContext.PurchaseInvoices.AsNoTracking()
                .Where(p => storeIds.Contains(p.StoreId))
                .ToListAsync(ct);

        var totalsByStore = invoices
            .GroupBy(p => p.StoreId)
            .ToDictionary(
                g => g.Key,
                g => (
                    Volume: g.Sum(x => x.TotalAmount.ToDecimal()),
                    Paid: g.Sum(x => x.PaidAmount.ToDecimal())));

        return stores.Select(s =>
        {
            totalsByStore.TryGetValue(s.Id, out var agg);
            return new ContactSummaryDto(
                s.Id, s.Name, s.Phone, s.Address, s.Notes, s.IsActive,
                agg.Volume, agg.Paid, agg.Volume - agg.Paid, s.CreatedAtUtc);
        }).ToList();
    }

    public async Task<ContactStatementDto?> GetStatementAsync(Guid storeId, CancellationToken ct)
    {
        var store = await dbContext.Stores.AsNoTracking().FirstOrDefaultAsync(s => s.Id == storeId, ct);
        if (store is null) return null;

        var invoices = await dbContext.PurchaseInvoices
            .AsNoTracking()
            .Where(p => p.StoreId == storeId)
            .OrderBy(p => p.InvoiceDateUtc)
            .ToListAsync(ct);

        var lines = new List<ContactStatementLineDto>();
        decimal running = 0m;
        decimal totalVol = 0m;
        decimal totalPaid = 0m;

        foreach (var inv in invoices)
        {
            var total = inv.TotalAmount.ToDecimal();
            var paid = inv.PaidAmount.ToDecimal();
            totalVol += total;
            totalPaid += paid;

            running += total;
            lines.Add(new ContactStatementLineDto(
                inv.InvoiceDateUtc, "Purchase", inv.InvoiceNumber, 0m, total, running, inv.Notes));

            if (paid > 0m)
            {
                running -= paid;
                lines.Add(new ContactStatementLineDto(
                    inv.InvoiceDateUtc, "Payment", inv.InvoiceNumber, paid, 0m, running, inv.Notes));
            }
        }

        var summary = new ContactSummaryDto(
            store.Id, store.Name, store.Phone, store.Address, store.Notes, store.IsActive,
            totalVol, totalPaid, totalVol - totalPaid, store.CreatedAtUtc);

        return new ContactStatementDto(summary, lines);
    }

    public async Task<bool> HasOperationalHistoryAsync(Guid storeId, CancellationToken ct)
        => await dbContext.PurchaseInvoices.AnyAsync(p => p.StoreId == storeId, ct)
        || await dbContext.Payments.AnyAsync(p => p.StoreId == storeId, ct);

    public async Task AddAsync(Store store, CancellationToken ct)
        => await dbContext.Stores.AddAsync(store, ct);

    public void Remove(Store store) => dbContext.Stores.Remove(store);
}

internal sealed class ClientRepository(AppDbContext dbContext) : IClientRepository
{
    public Task<Client?> GetByIdAsync(Guid id, CancellationToken ct)
        => dbContext.Clients.FirstOrDefaultAsync(c => c.Id == id, ct);

    public Task<Client?> GetByNormalizedNameAsync(string normalizedName, CancellationToken ct)
        => dbContext.Clients.FirstOrDefaultAsync(c => c.NormalizedName == normalizedName, ct);

    public async Task<IReadOnlyList<ContactSummaryDto>> ListSummariesAsync(string? search, bool includeInactive, CancellationToken ct)
    {
        var query = dbContext.Clients.AsNoTracking();
        if (!includeInactive)
        {
            query = query.Where(c => c.IsActive);
        }

        var list = await query.OrderBy(c => c.Name).ToListAsync(ct);
        IEnumerable<Client> filtered = list;
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            filtered = filtered.Where(c =>
                c.Name.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                (c.Phone?.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false));
        }

        var clients = filtered.ToList();
        var clientIds = clients.Select(c => c.Id).ToList();
        var invoices = clientIds.Count == 0
            ? []
            : await dbContext.SalesInvoices.AsNoTracking()
                .Where(s => clientIds.Contains(s.ClientId))
                .ToListAsync(ct);

        var totalsByClient = invoices
            .GroupBy(s => s.ClientId)
            .ToDictionary(
                g => g.Key,
                g => (
                    Volume: g.Sum(x => x.TotalAmount.ToDecimal()),
                    Paid: g.Sum(x => x.PaidAmount.ToDecimal())));

        return clients.Select(c =>
        {
            totalsByClient.TryGetValue(c.Id, out var agg);
            return new ContactSummaryDto(
                c.Id, c.Name, c.Phone, c.Address, c.Notes, c.IsActive,
                agg.Volume, agg.Paid, agg.Volume - agg.Paid, c.CreatedAtUtc);
        }).ToList();
    }

    public async Task<ContactStatementDto?> GetStatementAsync(Guid clientId, CancellationToken ct)
    {
        var client = await dbContext.Clients.AsNoTracking().FirstOrDefaultAsync(c => c.Id == clientId, ct);
        if (client is null) return null;

        var invoices = await dbContext.SalesInvoices
            .AsNoTracking()
            .Where(s => s.ClientId == clientId)
            .OrderBy(s => s.InvoiceDateUtc)
            .ToListAsync(ct);

        var lines = new List<ContactStatementLineDto>();
        decimal running = 0m;
        decimal totalVol = 0m;
        decimal totalPaid = 0m;

        foreach (var inv in invoices)
        {
            var total = inv.TotalAmount.ToDecimal();
            var paid = inv.PaidAmount.ToDecimal();
            totalVol += total;
            totalPaid += paid;

            running += total;
            lines.Add(new ContactStatementLineDto(
                inv.InvoiceDateUtc, "Sale", inv.InvoiceNumber, total, 0m, running, inv.Notes));

            if (paid > 0m)
            {
                running -= paid;
                lines.Add(new ContactStatementLineDto(
                    inv.InvoiceDateUtc, "Payment", inv.InvoiceNumber, 0m, paid, running, inv.Notes));
            }
        }

        var summary = new ContactSummaryDto(
            client.Id, client.Name, client.Phone, client.Address, client.Notes, client.IsActive,
            totalVol, totalPaid, totalVol - totalPaid, client.CreatedAtUtc);

        return new ContactStatementDto(summary, lines);
    }

    public async Task<bool> HasOperationalHistoryAsync(Guid clientId, CancellationToken ct)
        => await dbContext.SalesInvoices.AnyAsync(s => s.ClientId == clientId, ct)
        || await dbContext.Payments.AnyAsync(p => p.ClientId == clientId, ct);

    public async Task AddAsync(Client client, CancellationToken ct)
        => await dbContext.Clients.AddAsync(client, ct);

    public void Remove(Client client) => dbContext.Clients.Remove(client);
}
