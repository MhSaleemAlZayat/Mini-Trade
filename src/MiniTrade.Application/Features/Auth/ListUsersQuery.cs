using MiniTrade.Application.Abstractions.Persistence;
using MiniTrade.Application.Abstractions.Security;
using MiniTrade.Application.Common;
using MiniTrade.Application.DTOs;
using MiniTrade.Domain.Common;

namespace MiniTrade.Application.Features.Auth;

public sealed record ListUsersQuery;

public sealed class ListUsersHandler(
    IUserRepository users,
    ICurrentUserService currentUser)
{
    public async Task<Result<IReadOnlyList<UserDto>>> HandleAsync(ListUsersQuery query, CancellationToken ct)
    {
        var admin = AuthGuard.EnsureAdmin(currentUser);
        if (admin.IsFailure)
        {
            return admin.Error;
        }

        var list = await users.ListAsync(ct);
        return list.Select(u => u.ToDto()).ToList();
    }
}
