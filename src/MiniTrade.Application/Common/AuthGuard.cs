using MiniTrade.Application.Abstractions.Security;
using MiniTrade.Domain.Common;
using MiniTrade.Domain.Enums;

namespace MiniTrade.Application.Common;

internal static class AuthGuard
{
    public static Result EnsureAuthenticated(ICurrentUserService currentUser)
    {
        if (!currentUser.IsAuthenticated || currentUser.UserId is null)
        {
            return Error.Unauthorized("Auth.NotAuthenticated", "User must be signed in.");
        }

        return Result.Success();
    }

    public static Result EnsureAdmin(ICurrentUserService currentUser)
    {
        var authResult = EnsureAuthenticated(currentUser);
        if (authResult.IsFailure)
        {
            return authResult;
        }

        if (currentUser.Role != UserRole.Admin)
        {
            return Error.Forbidden("Auth.AdminRequired", "Administrator role is required.");
        }

        return Result.Success();
    }
}
