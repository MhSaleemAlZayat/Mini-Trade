using MiniTrade.Application.DTOs;
using MiniTrade.Domain.Entities;

namespace MiniTrade.Application.Common;

internal static class DtoMappers
{
    public static UserDto ToDto(this User user) => new(
        user.Id,
        user.Username,
        user.Role,
        user.IsActive,
        user.CreatedAtUtc);

    public static AppSettingsDto ToDto(this AppSettings settings) => new(
        settings.BusinessName,
        settings.Address,
        settings.Phone,
        settings.CurrencyCode,
        settings.CurrencySymbol,
        settings.TaxEnabled,
        settings.DefaultTaxRatePercent,
        settings.UiLanguage,
        settings.AutoBackupOnExit,
        settings.BackupFolderPath,
        settings.LastBackupAtUtc,
        settings.ThemeMode);
}
