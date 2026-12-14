using MiniTrade.Application.Abstractions.Diagnostics;
using MiniTrade.Application.Abstractions.Security;
using MiniTrade.Application.Common;
using MiniTrade.Application.DTOs;
using MiniTrade.Domain.Common;

namespace MiniTrade.Application.Features.Settings;

public sealed record GetSystemHealthQuery;

public sealed class GetSystemHealthHandler(
    IAppHealthService healthService,
    ICurrentUserService currentUser)
{
    public async Task<Result<SystemHealthDto>> HandleAsync(GetSystemHealthQuery query, CancellationToken ct)
    {
        var auth = AuthGuard.EnsureAuthenticated(currentUser);
        if (auth.IsFailure)
        {
            return auth.Error;
        }

        return await healthService.CheckHealthAsync(ct);
    }
}
