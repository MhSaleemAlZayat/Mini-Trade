using Microsoft.EntityFrameworkCore;
using MiniTrade.Application.Abstractions.Persistence;
using MiniTrade.Domain.Entities;

namespace MiniTrade.Infrastructure.Persistence.Repositories;

internal sealed class CategoryRepository(AppDbContext dbContext) : ICategoryRepository
{
    public Task<Category?> GetByIdAsync(Guid id, CancellationToken ct)
        => dbContext.Categories.FirstOrDefaultAsync(c => c.Id == id, ct);

    public Task<Category?> GetByNormalizedNameAsync(string normalizedName, CancellationToken ct)
        => dbContext.Categories.FirstOrDefaultAsync(c => c.NormalizedName == normalizedName, ct);

    public async Task<IReadOnlyList<Category>> GetByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct)
    {
        if (ids.Count == 0) return [];
        return await dbContext.Categories.Where(c => ids.Contains(c.Id)).ToListAsync(ct);
    }

    public async Task<IReadOnlyList<Category>> ListAsync(bool includeInactive, CancellationToken ct)
    {
        var query = dbContext.Categories.AsNoTracking();
        if (!includeInactive)
        {
            query = query.Where(c => c.IsActive);
        }

        return await query.OrderBy(c => c.Name).ToListAsync(ct);
    }

    public Task<bool> IsAssignedToAnyItemAsync(Guid categoryId, CancellationToken ct)
        => dbContext.ItemCategories.AnyAsync(x => x.CategoryId == categoryId, ct);

    public async Task AddAsync(Category category, CancellationToken ct)
        => await dbContext.Categories.AddAsync(category, ct);

    public void Remove(Category category) => dbContext.Categories.Remove(category);
}

internal sealed class ItemTypeRepository(AppDbContext dbContext) : IItemTypeRepository
{
    public Task<ItemType?> GetByIdAsync(Guid id, CancellationToken ct)
        => dbContext.ItemTypes.FirstOrDefaultAsync(t => t.Id == id, ct);

    public Task<ItemType?> GetByNormalizedNameAsync(string normalizedName, CancellationToken ct)
        => dbContext.ItemTypes.FirstOrDefaultAsync(t => t.NormalizedName == normalizedName, ct);

    public async Task<IReadOnlyList<ItemType>> GetByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct)
    {
        if (ids.Count == 0) return [];
        return await dbContext.ItemTypes.Where(t => ids.Contains(t.Id)).ToListAsync(ct);
    }

    public async Task<IReadOnlyList<ItemType>> ListAsync(bool includeInactive, CancellationToken ct)
    {
        var query = dbContext.ItemTypes.AsNoTracking();
        if (!includeInactive)
        {
            query = query.Where(t => t.IsActive);
        }

        return await query.OrderBy(t => t.Name).ToListAsync(ct);
    }

    public Task<bool> IsAssignedToAnyItemAsync(Guid itemTypeId, CancellationToken ct)
        => dbContext.ItemTypeAssignments.AnyAsync(x => x.ItemTypeId == itemTypeId, ct);

    public async Task AddAsync(ItemType itemType, CancellationToken ct)
        => await dbContext.ItemTypes.AddAsync(itemType, ct);

    public void Remove(ItemType itemType) => dbContext.ItemTypes.Remove(itemType);
}
