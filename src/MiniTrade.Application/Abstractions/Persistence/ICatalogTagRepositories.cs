using MiniTrade.Domain.Entities;

namespace MiniTrade.Application.Abstractions.Persistence;

public interface ICategoryRepository
{
    Task<Category?> GetByIdAsync(Guid id, CancellationToken ct);
    Task<Category?> GetByNormalizedNameAsync(string normalizedName, CancellationToken ct);
    Task<IReadOnlyList<Category>> GetByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct);
    Task<IReadOnlyList<Category>> ListAsync(bool includeInactive, CancellationToken ct);
    Task<bool> IsAssignedToAnyItemAsync(Guid categoryId, CancellationToken ct);
    Task AddAsync(Category category, CancellationToken ct);
    void Remove(Category category);
}

public interface IItemTypeRepository
{
    Task<ItemType?> GetByIdAsync(Guid id, CancellationToken ct);
    Task<ItemType?> GetByNormalizedNameAsync(string normalizedName, CancellationToken ct);
    Task<IReadOnlyList<ItemType>> GetByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct);
    Task<IReadOnlyList<ItemType>> ListAsync(bool includeInactive, CancellationToken ct);
    Task<bool> IsAssignedToAnyItemAsync(Guid itemTypeId, CancellationToken ct);
    Task AddAsync(ItemType itemType, CancellationToken ct);
    void Remove(ItemType itemType);
}
