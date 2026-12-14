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

        return filtered
            .Select(s => new ContactSummaryDto(s.Id, s.Name, s.Phone, s.Address, s.Notes, s.IsActive, 0m, 0m, 0m, s.CreatedAtUtc))
            .ToList();
    }

    public async Task<ContactStatementDto?> GetStatementAsync(Guid storeId, CancellationToken ct)
    {
        var store = await dbContext.Stores.AsNoTracking().FirstOrDefaultAsync(s => s.Id == storeId, ct);
        if (store is null) return null;

        var summary = new ContactSummaryDto(store.Id, store.Name, store.Phone, store.Address, store.Notes, store.IsActive, 0m, 0m, 0m, store.CreatedAtUtc);
        return new ContactStatementDto(summary, []);
    }

    public Task<bool> HasOperationalHistoryAsync(Guid storeId, CancellationToken ct)
        => Task.FromResult(false);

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

        return filtered
            .Select(c => new ContactSummaryDto(c.Id, c.Name, c.Phone, c.Address, c.Notes, c.IsActive, 0m, 0m, 0m, c.CreatedAtUtc))
            .ToList();
    }

    public async Task<ContactStatementDto?> GetStatementAsync(Guid clientId, CancellationToken ct)
    {
        var client = await dbContext.Clients.AsNoTracking().FirstOrDefaultAsync(c => c.Id == clientId, ct);
        if (client is null) return null;

        var summary = new ContactSummaryDto(client.Id, client.Name, client.Phone, client.Address, client.Notes, client.IsActive, 0m, 0m, 0m, client.CreatedAtUtc);
        return new ContactStatementDto(summary, []);
    }

    public Task<bool> HasOperationalHistoryAsync(Guid clientId, CancellationToken ct)
        => Task.FromResult(false);

    public async Task AddAsync(Client client, CancellationToken ct)
        => await dbContext.Clients.AddAsync(client, ct);

    public void Remove(Client client) => dbContext.Clients.Remove(client);
}
