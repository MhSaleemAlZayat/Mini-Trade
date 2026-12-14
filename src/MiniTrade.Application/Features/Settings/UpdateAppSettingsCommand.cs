using FluentValidation;
using Microsoft.Extensions.Logging;
using MiniTrade.Application.Abstractions.Persistence;
using MiniTrade.Application.Abstractions.Security;
using MiniTrade.Application.Common;
using MiniTrade.Application.DTOs;
using MiniTrade.Application.Validators;
using MiniTrade.Domain.Common;
using MiniTrade.Domain.Enums;
using MiniTrade.Domain.ValueObjects;

namespace MiniTrade.Application.Features.Settings;

public sealed record UpdateAppSettingsCommand(
    string BusinessName,
    string? Address,
    string? Phone,
    string CurrencyCode,
    string CurrencySymbol,
    bool TaxEnabled,
    decimal DefaultTaxRatePercent,
    AppLanguage UiLanguage,
    bool AutoBackupOnExit,
    string? BackupFolderPath,
    AppThemeMode ThemeMode = AppThemeMode.System);

public sealed class UpdateAppSettingsHandler(
    ISettingsRepository settingsRepository,
    IUnitOfWork unitOfWork,
    ICurrentUserService currentUser,
    IValidator<UpdateAppSettingsCommand> validator,
    ILogger<UpdateAppSettingsHandler> logger)
{
    public async Task<Result<AppSettingsDto>> HandleAsync(UpdateAppSettingsCommand command, CancellationToken ct)
    {
        var admin = AuthGuard.EnsureAdmin(currentUser);
        if (admin.IsFailure)
        {
            return admin.Error;
        }

        var validation = await validator.ValidateToResultAsync(command, ct);
        if (validation.IsFailure)
        {
            return validation.Error;
        }

        var settings = await settingsRepository.GetAsync(ct);
        if (settings is null)
        {
            return Error.NotFound("Settings.NotFound", "Application settings have not been initialized.");
        }

        var rateResult = TaxRate.Create(command.DefaultTaxRatePercent);
        if (rateResult.IsFailure)
        {
            return rateResult.Error;
        }

        var updateResult = settings.Update(
            command.BusinessName,
            command.Address,
            command.Phone,
            command.CurrencyCode,
            command.CurrencySymbol,
            command.TaxEnabled,
            rateResult.Value,
            command.UiLanguage,
            command.AutoBackupOnExit,
            command.BackupFolderPath,
            command.ThemeMode);

        if (updateResult.IsFailure)
        {
            return updateResult.Error;
        }

        await unitOfWork.SaveChangesAsync(ct);
        logger.LogInformation("Admin {AdminId} updated application settings", currentUser.UserId);
        return settings.ToDto();
    }
}
