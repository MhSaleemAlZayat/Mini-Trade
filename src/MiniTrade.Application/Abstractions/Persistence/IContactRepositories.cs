using MiniTrade.Application.DTOs;
using MiniTrade.Domain.Entities;

namespace MiniTrade.Application.Abstractions.Persistence;

public interface IStoreRepository
{
    Task<Store?> GetByIdAsync(Guid id, CancellationToken ct);
    Task<Store?> GetByNormalizedNameAsync(string normalizedName, CancellationToken ct);
    Task<IReadOnlyList<ContactSummaryDto>> ListSummariesAsync(string? search, bool includeInactive, CancellationToken ct);
    Task<ContactStatementDto?> GetStatementAsync(Guid storeId, CancellationToken ct);
    Task<bool> HasOperationalHistoryAsync(Guid storeId, CancellationToken ct);
    Task AddAsync(Store store, CancellationToken ct);
    void Remove(Store store);
}

public interface IClientRepository
{
    Task<Client?> GetByIdAsync(Guid id, CancellationToken ct);
    Task<Client?> GetByNormalizedNameAsync(string normalizedName, CancellationToken ct);
    Task<IReadOnlyList<ContactSummaryDto>> ListSummariesAsync(string? search, bool includeInactive, CancellationToken ct);
    Task<ContactStatementDto?> GetStatementAsync(Guid clientId, CancellationToken ct);
    Task<bool> HasOperationalHistoryAsync(Guid clientId, CancellationToken ct);
    Task AddAsync(Client client, CancellationToken ct);
    void Remove(Client client);
}
