using MiniTrade.Application.Abstractions.Persistence;
using MiniTrade.Application.Common;
using MiniTrade.Application.DTOs;
using MiniTrade.Domain.Common;

namespace MiniTrade.Application.Features.Settings;

public sealed record GetAppSettingsQuery;

public sealed class GetAppSettingsHandler(ISettingsRepository settingsRepository)
{
    public async Task<Result<AppSettingsDto>> HandleAsync(GetAppSettingsQuery query, CancellationToken ct)
    {
        var settings = await settingsRepository.GetAsync(ct);
        if (settings is null)
        {
            return Error.NotFound("Settings.NotFound", "Application settings have not been initialized.");
        }

        return settings.ToDto();
    }
}
