using MiniTrade.Application.DTOs;
using MiniTrade.Domain.Entities;

namespace MiniTrade.Application.Abstractions.Persistence;

public interface IItemRepository
{
    Task<Item?> GetByIdAsync(Guid id, CancellationToken ct);
    Task<Item?> GetByNormalizedSkuAsync(string normalizedSku, CancellationToken ct);
    Task<IReadOnlyList<Item>> ListAsync(ItemFilter filter, CancellationToken ct);
    Task<bool> HasOperationalHistoryAsync(Guid itemId, CancellationToken ct);
    Task AddAsync(Item item, CancellationToken ct);
    Task AddStockMovementAsync(StockMovement movement, CancellationToken ct);
    Task<IReadOnlyList<StockMovement>> ListStockMovementsAsync(Guid itemId, CancellationToken ct);
}
