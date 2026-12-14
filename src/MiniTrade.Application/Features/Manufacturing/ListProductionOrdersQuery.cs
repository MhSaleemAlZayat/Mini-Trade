using MiniTrade.Application.Abstractions.Persistence;
using MiniTrade.Application.Abstractions.Security;
using MiniTrade.Application.Common;
using MiniTrade.Application.DTOs;
using MiniTrade.Domain.Common;

namespace MiniTrade.Application.Features.Manufacturing;

public sealed record ListProductionOrdersQuery(
    DateTimeOffset? FromDateUtc = null,
    DateTimeOffset? ToDateUtc = null,
    Guid? OutputItemId = null);

public sealed class ListProductionOrdersHandler(IProductionRepository production, ICurrentUserService currentUser)
{
    public async Task<Result<IReadOnlyList<ProductionOrderDto>>> HandleAsync(ListProductionOrdersQuery query, CancellationToken ct)
    {
        var auth = AuthGuard.EnsureAuthenticated(currentUser);
        if (auth.IsFailure) return auth.Error;

        return Result.Success(await production.ListOrdersAsync(query.FromDateUtc, query.ToDateUtc, query.OutputItemId, ct));
    }
}
