using MiniTrade.Application.Abstractions.Persistence;
using MiniTrade.Application.Abstractions.Security;
using MiniTrade.Application.Common;
using MiniTrade.Application.DTOs;
using MiniTrade.Domain.Common;

namespace MiniTrade.Application.Features.Items;

public sealed record ListItemsQuery(ItemFilter Filter);
public sealed record GetItemDetailQuery(Guid ItemId);
public sealed record GetItemStockMovementsQuery(Guid ItemId);

public sealed class ListItemsHandler(IItemRepository items, ICurrentUserService currentUser)
{
    public async Task<Result<IReadOnlyList<ItemSummaryDto>>> HandleAsync(ListItemsQuery query, CancellationToken ct)
    {
        var auth = AuthGuard.EnsureAuthenticated(currentUser);
        if (auth.IsFailure) return auth.Error;

        var list = await items.ListAsync(query.Filter, ct);
        return list.Select(i => i.ToDto()).ToList();
    }
}

public sealed class GetItemDetailHandler(IItemRepository items, ICurrentUserService currentUser)
{
    public async Task<Result<ItemSummaryDto>> HandleAsync(GetItemDetailQuery query, CancellationToken ct)
    {
        var auth = AuthGuard.EnsureAuthenticated(currentUser);
        if (auth.IsFailure) return auth.Error;

        var item = await items.GetByIdAsync(query.ItemId, ct);
        return item is null
            ? Error.NotFound("Inventory.ItemNotFound", "Item was not found.")
            : item.ToDto();
    }
}

public sealed class GetItemStockMovementsHandler(IItemRepository items, ICurrentUserService currentUser)
{
    public async Task<Result<IReadOnlyList<StockMovementDto>>> HandleAsync(GetItemStockMovementsQuery query, CancellationToken ct)
    {
        var auth = AuthGuard.EnsureAuthenticated(currentUser);
        if (auth.IsFailure) return auth.Error;

        var movements = await items.ListStockMovementsAsync(query.ItemId, ct);
        return movements.Select(m => m.ToDto()).ToList();
    }
}
