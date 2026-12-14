using MiniTrade.Application.Abstractions.Persistence;

namespace MiniTrade.Application.Features.Auth;

public sealed record HasAnyUsersQuery;

public sealed class HasAnyUsersHandler(IUserRepository users)
{
    public Task<bool> HandleAsync(HasAnyUsersQuery query, CancellationToken ct)
    {
        return users.AnyUsersExistAsync(ct);
    }
}
