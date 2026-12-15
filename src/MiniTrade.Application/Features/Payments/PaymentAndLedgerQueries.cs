using MiniTrade.Application.Abstractions.Persistence;
using MiniTrade.Application.Abstractions.Security;
using MiniTrade.Application.Common;
using MiniTrade.Application.DTOs;
using MiniTrade.Domain.Common;

namespace MiniTrade.Application.Features.Payments;

public sealed record ListPaymentsQuery(PaymentFilter Filter);

public sealed class ListPaymentsHandler(
    IPaymentRepository payments,
    ICurrentUserService currentUser)
{
    public async Task<Result<IReadOnlyList<PaymentDto>>> HandleAsync(ListPaymentsQuery query, CancellationToken ct)
    {
        var auth = AuthGuard.EnsureAuthenticated(currentUser);
        if (auth.IsFailure) return auth.Error;

        var list = await payments.ListAsync(query.Filter, ct);
        return Result.Success(list);
    }
}

public sealed record QueryLedgerEntriesQuery(LedgerFilter Filter);

public sealed class QueryLedgerEntriesHandler(
    ILedgerRepository ledger,
    ICurrentUserService currentUser)
{
    public async Task<Result<IReadOnlyList<LedgerEntryDto>>> HandleAsync(QueryLedgerEntriesQuery query, CancellationToken ct)
    {
        var auth = AuthGuard.EnsureAuthenticated(currentUser);
        if (auth.IsFailure) return auth.Error;

        var list = await ledger.QueryAsync(query.Filter, ct);
        return Result.Success(list);
    }
}
