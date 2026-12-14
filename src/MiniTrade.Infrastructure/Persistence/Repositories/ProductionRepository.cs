using Microsoft.EntityFrameworkCore;
using MiniTrade.Application.Abstractions.Persistence;
using MiniTrade.Application.DTOs;
using MiniTrade.Domain.Entities;

namespace MiniTrade.Infrastructure.Persistence.Repositories;

internal sealed class ProductionRepository(AppDbContext dbContext) : IProductionRepository
{
    public Task<BomRecipe?> GetRecipeByIdAsync(Guid id, CancellationToken ct)
        => dbContext.BomRecipes.Include(r => r.Lines).FirstOrDefaultAsync(r => r.Id == id, ct);

    public Task<BomRecipe?> GetRecipeByNormalizedNameAsync(string normalizedName, CancellationToken ct)
        => dbContext.BomRecipes.FirstOrDefaultAsync(r => r.NormalizedName == normalizedName, ct);

    public async Task<IReadOnlyList<BomRecipeDto>> ListRecipesAsync(Guid? outputItemId, bool includeInactive, CancellationToken ct)
    {
        var query = dbContext.BomRecipes.AsNoTracking().Include(r => r.Lines).AsQueryable();
        if (!includeInactive) query = query.Where(r => r.IsActive);
        if (outputItemId.HasValue) query = query.Where(r => r.OutputItemId == outputItemId.Value);

        var recipes = await query.OrderBy(r => r.Name).ToListAsync(ct);
        var itemIds = recipes.Select(r => r.OutputItemId)
            .Concat(recipes.SelectMany(r => r.Lines.Select(l => l.ComponentItemId)))
            .Distinct()
            .ToList();

        var itemsLookup = await dbContext.Items.AsNoTracking()
            .Where(i => itemIds.Contains(i.Id))
            .ToDictionaryAsync(i => i.Id, ct);

        return recipes.Select(r =>
        {
            itemsLookup.TryGetValue(r.OutputItemId, out var outItem);
            var lines = r.Lines.Select(l =>
            {
                itemsLookup.TryGetValue(l.ComponentItemId, out var comp);
                return new BomLineDto(
                    l.Id,
                    l.ComponentItemId,
                    comp?.Sku ?? string.Empty,
                    comp?.Name ?? string.Empty,
                    comp?.Unit ?? string.Empty,
                    l.QuantityRequired,
                    comp?.QuantityOnHand ?? 0m,
                    comp?.AvgUnitCost.ToDecimal() ?? 0m);
            }).ToList();

            return new BomRecipeDto(
                r.Id,
                r.Name,
                r.OutputItemId,
                outItem?.Sku ?? string.Empty,
                outItem?.Name ?? string.Empty,
                outItem?.Unit ?? string.Empty,
                r.DefaultOutputQuantity,
                r.DefaultLaborCost.ToDecimal(),
                r.IsActive,
                lines);
        }).ToList();
    }

    public async Task AddRecipeAsync(BomRecipe recipe, CancellationToken ct)
        => await dbContext.BomRecipes.AddAsync(recipe, ct);

    public void RemoveRecipe(BomRecipe recipe) => dbContext.BomRecipes.Remove(recipe);

    public async Task<string> GetNextOrderNumberAsync(CancellationToken ct)
    {
        var count = await dbContext.ProductionOrders.CountAsync(ct);
        var next = count + 1;
        while (await dbContext.ProductionOrders.AnyAsync(o => o.OrderNumber == $"PRD-{next:D5}", ct))
        {
            next++;
        }

        return $"PRD-{next:D5}";
    }

    public async Task<IReadOnlyList<ProductionOrderDto>> ListOrdersAsync(
        DateTimeOffset? fromUtc,
        DateTimeOffset? toUtc,
        Guid? outputItemId,
        CancellationToken ct)
    {
        var query = dbContext.ProductionOrders.AsNoTracking().Include(o => o.Consumptions).AsQueryable();
        if (fromUtc.HasValue) query = query.Where(o => o.ProducedAtUtc >= fromUtc.Value);
        if (toUtc.HasValue) query = query.Where(o => o.ProducedAtUtc <= toUtc.Value);
        if (outputItemId.HasValue) query = query.Where(o => o.OutputItemId == outputItemId.Value);

        var orders = await query.OrderByDescending(o => o.ProducedAtUtc).ToListAsync(ct);
        var itemIds = orders.Select(o => o.OutputItemId)
            .Concat(orders.SelectMany(o => o.Consumptions.Select(c => c.ComponentItemId)))
            .Distinct()
            .ToList();

        var itemsLookup = await dbContext.Items.AsNoTracking()
            .Where(i => itemIds.Contains(i.Id))
            .ToDictionaryAsync(i => i.Id, ct);

        return orders.Select(o =>
        {
            itemsLookup.TryGetValue(o.OutputItemId, out var outItem);
            var consumptions = o.Consumptions.Select(c =>
            {
                itemsLookup.TryGetValue(c.ComponentItemId, out var comp);
                return new ProductionConsumptionDto(
                    c.Id,
                    c.ComponentItemId,
                    comp?.Sku ?? string.Empty,
                    comp?.Name ?? string.Empty,
                    comp?.Unit ?? string.Empty,
                    c.QuantityUsed,
                    c.UnitCostAtConsumption.ToDecimal(),
                    c.LineTotalCost.ToDecimal());
            }).ToList();

            return new ProductionOrderDto(
                o.Id,
                o.OrderNumber,
                o.BomRecipeId,
                o.OutputItemId,
                outItem?.Sku ?? string.Empty,
                outItem?.Name ?? string.Empty,
                outItem?.Unit ?? string.Empty,
                o.OutputQuantity,
                o.ComponentsTotalCost.ToDecimal(),
                o.LaborOrOverheadCost.ToDecimal(),
                o.TotalCost.ToDecimal(),
                o.UnitCost.ToDecimal(),
                o.ProducedAtUtc,
                o.Notes,
                consumptions);
        }).ToList();
    }

    public async Task AddOrderAsync(ProductionOrder order, CancellationToken ct)
        => await dbContext.ProductionOrders.AddAsync(order, ct);
}
