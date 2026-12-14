using Microsoft.EntityFrameworkCore;
using MiniTrade.Application.Abstractions.Persistence;
using MiniTrade.Application.DTOs;
using MiniTrade.Domain.Entities;

namespace MiniTrade.Infrastructure.Persistence.Repositories;

internal sealed class ItemRepository(AppDbContext dbContext) : IItemRepository
{
    public Task<Item?> GetByIdAsync(Guid id, CancellationToken ct)
    {
        return dbContext.Items
            .Include(i => i.Categories)
                .ThenInclude(c => c.Category)
            .Include(i => i.ItemTypes)
                .ThenInclude(t => t.ItemType)
            .FirstOrDefaultAsync(i => i.Id == id, ct);
    }

    public Task<Item?> GetByNormalizedSkuAsync(string normalizedSku, CancellationToken ct)
    {
        return dbContext.Items.FirstOrDefaultAsync(i => i.NormalizedSku == normalizedSku, ct);
    }

    public async Task<IReadOnlyList<Item>> ListAsync(ItemFilter filter, CancellationToken ct)
    {
        var query = dbContext.Items
            .AsNoTracking()
            .Include(i => i.Categories)
                .ThenInclude(c => c.Category)
            .Include(i => i.ItemTypes)
                .ThenInclude(t => t.ItemType)
            .AsQueryable();

        if (!filter.IncludeInactive)
        {
            query = query.Where(i => i.IsActive);
        }

        if (filter.CanPurchase.HasValue)
        {
            query = query.Where(i => i.CanPurchase == filter.CanPurchase.Value);
        }

        if (filter.CanManufacture.HasValue)
        {
            query = query.Where(i => i.CanManufacture == filter.CanManufacture.Value);
        }

        if (filter.CanSell.HasValue)
        {
            query = query.Where(i => i.CanSell == filter.CanSell.Value);
        }

        if (filter.CategoryIds is { Count: > 0 } categoryIds)
        {
            query = query.Where(i => i.Categories.Any(c => categoryIds.Contains(c.CategoryId)));
        }

        if (filter.ItemTypeIds is { Count: > 0 } itemTypeIds)
        {
            query = query.Where(i => i.ItemTypes.Any(t => itemTypeIds.Contains(t.ItemTypeId)));
        }

        var items = await query.OrderBy(i => i.Name).ToListAsync(ct);

        IEnumerable<Item> filtered = items;

        if (filter.LowStockOnly)
        {
            filtered = filtered.Where(i => i.IsLowStock);
        }

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var term = filter.Search.Trim();
            filtered = filtered.Where(i =>
                i.Name.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                i.Sku.Contains(term, StringComparison.OrdinalIgnoreCase));
        }

        return filtered.ToList();
    }

    public async Task<bool> HasOperationalHistoryAsync(Guid itemId, CancellationToken ct)
    {
        return await dbContext.StockMovements.AnyAsync(m => m.ItemId == itemId, ct)
            || await dbContext.PurchaseLines.AnyAsync(l => l.ItemId == itemId, ct)
            || await dbContext.SalesLines.AnyAsync(l => l.ItemId == itemId, ct);
    }

    public async Task AddAsync(Item item, CancellationToken ct)
    {
        await dbContext.Items.AddAsync(item, ct);
    }

    public async Task AddStockMovementAsync(StockMovement movement, CancellationToken ct)
    {
        await dbContext.StockMovements.AddAsync(movement, ct);
    }

    public async Task<IReadOnlyList<StockMovement>> ListStockMovementsAsync(Guid itemId, CancellationToken ct)
    {
        return await dbContext.StockMovements
            .AsNoTracking()
            .Where(m => m.ItemId == itemId)
            .OrderByDescending(m => m.OccurredAtUtc)
            .ToListAsync(ct);
    }
}
