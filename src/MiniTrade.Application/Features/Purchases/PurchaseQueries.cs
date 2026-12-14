using MiniTrade.Application.Abstractions.Persistence;
using MiniTrade.Application.Abstractions.Security;
using MiniTrade.Application.Common;
using MiniTrade.Application.DTOs;
using MiniTrade.Domain.Common;

namespace MiniTrade.Application.Features.Purchases;

public sealed record ListPurchasesQuery(PurchaseFilter Filter);
public sealed record GetPurchaseDetailQuery(Guid PurchaseInvoiceId);

public sealed class ListPurchasesHandler(IPurchaseRepository purchases, ICurrentUserService currentUser)
{
    public async Task<Result<IReadOnlyList<PurchaseSummaryDto>>> HandleAsync(ListPurchasesQuery query, CancellationToken ct)
    {
        var auth = AuthGuard.EnsureAuthenticated(currentUser);
        if (auth.IsFailure) return auth.Error;

        return Result.Success(await purchases.ListAsync(query.Filter, ct));
    }
}

public sealed class GetPurchaseDetailHandler(IPurchaseRepository purchases, ICurrentUserService currentUser)
{
    public async Task<Result<PurchaseDetailDto>> HandleAsync(GetPurchaseDetailQuery query, CancellationToken ct)
    {
        var auth = AuthGuard.EnsureAuthenticated(currentUser);
        if (auth.IsFailure) return auth.Error;

        var detail = await purchases.GetDetailByIdAsync(query.PurchaseInvoiceId, ct);
        return detail is null
            ? Error.NotFound("Purchase.NotFound", "Purchase invoice was not found.")
            : detail;
    }
}
