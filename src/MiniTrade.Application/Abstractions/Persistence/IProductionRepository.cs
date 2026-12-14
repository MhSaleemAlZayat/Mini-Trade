using MiniTrade.Application.DTOs;
using MiniTrade.Domain.Entities;

namespace MiniTrade.Application.Abstractions.Persistence;

public interface IProductionRepository
{
    Task<BomRecipe?> GetRecipeByIdAsync(Guid id, CancellationToken ct);
    Task<BomRecipe?> GetRecipeByNormalizedNameAsync(string normalizedName, CancellationToken ct);
    Task<IReadOnlyList<BomRecipeDto>> ListRecipesAsync(Guid? outputItemId, bool includeInactive, CancellationToken ct);
    Task AddRecipeAsync(BomRecipe recipe, CancellationToken ct);
    void RemoveRecipe(BomRecipe recipe);

    Task<string> GetNextOrderNumberAsync(CancellationToken ct);
    Task<IReadOnlyList<ProductionOrderDto>> ListOrdersAsync(DateTimeOffset? fromUtc, DateTimeOffset? toUtc, Guid? outputItemId, CancellationToken ct);
    Task AddOrderAsync(ProductionOrder order, CancellationToken ct);
}
