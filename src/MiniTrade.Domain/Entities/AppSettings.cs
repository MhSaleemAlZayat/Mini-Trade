using MiniTrade.Domain.Common;
using MiniTrade.Domain.Enums;
using MiniTrade.Domain.ValueObjects;

namespace MiniTrade.Domain.Entities;

/// <summary>
/// Singleton local configuration for business profile, single currency, optional VAT, and UI language.
/// </summary>
public sealed class AppSettings : Entity<int>
{
    public const int SingletonId = 1;

    private AppSettings()
    {
    }

    private AppSettings(
        int id,
        string businessName,
        string? address,
        string? phone,
        string currencyCode,
        string currencySymbol,
        bool taxEnabled,
        decimal defaultTaxRatePercent,
        AppLanguage uiLanguage,
        bool autoBackupOnExit,
        string? backupFolderPath,
        AppThemeMode themeMode = AppThemeMode.System) : base(id)
    {
        BusinessName = businessName;
        Address = address;
        Phone = phone;
        CurrencyCode = currencyCode;
        CurrencySymbol = currencySymbol;
        TaxEnabled = taxEnabled;
        DefaultTaxRatePercent = defaultTaxRatePercent;
        UiLanguage = uiLanguage;
        ThemeMode = themeMode;
        AutoBackupOnExit = autoBackupOnExit;
        BackupFolderPath = backupFolderPath;
    }

    public string BusinessName { get; private set; } = string.Empty;
    public string? Address { get; private set; }
    public string? Phone { get; private set; }
    public string CurrencyCode { get; private set; } = "USD";
    public string CurrencySymbol { get; private set; } = "$";
    public bool TaxEnabled { get; private set; }
    public decimal DefaultTaxRatePercent { get; private set; }
    public AppLanguage UiLanguage { get; private set; }
    public AppThemeMode ThemeMode { get; private set; } = AppThemeMode.System;
    public bool AutoBackupOnExit { get; private set; }
    public string? BackupFolderPath { get; private set; }
    public DateTimeOffset? LastBackupAtUtc { get; private set; }

    public static Result<AppSettings> Create(
        string businessName,
        string? address,
        string? phone,
        string currencyCode,
        string currencySymbol,
        bool taxEnabled,
        TaxRate defaultTaxRate,
        AppLanguage uiLanguage,
        bool autoBackupOnExit = false,
        string? backupFolderPath = null,
        AppThemeMode themeMode = AppThemeMode.System)
    {
        var settings = new AppSettings(
            SingletonId,
            string.Empty,
            null,
            null,
            "USD",
            "$",
            false,
            0m,
            AppLanguage.En,
            false,
            null);

        var updateResult = settings.Update(
            businessName,
            address,
            phone,
            currencyCode,
            currencySymbol,
            taxEnabled,
            defaultTaxRate,
            uiLanguage,
            autoBackupOnExit,
            backupFolderPath,
            themeMode);

        return updateResult.IsSuccess
            ? settings
            : Result.Failure<AppSettings>(updateResult.Error);
    }

    public Result Update(
        string businessName,
        string? address,
        string? phone,
        string currencyCode,
        string currencySymbol,
        bool taxEnabled,
        TaxRate defaultTaxRate,
        AppLanguage uiLanguage,
        bool autoBackupOnExit,
        string? backupFolderPath,
        AppThemeMode themeMode = AppThemeMode.System)
    {
        var trimmedName = businessName.Trim();
        var trimmedCode = currencyCode.Trim().ToUpperInvariant();
        var trimmedSymbol = currencySymbol.Trim();

        if (string.IsNullOrWhiteSpace(trimmedName) || trimmedName.Length > 120)
        {
            return Error.Validation("Settings.BusinessNameInvalid", "Business name must be between 1 and 120 characters.");
        }

        if (string.IsNullOrWhiteSpace(trimmedCode) || trimmedCode.Length > 10)
        {
            return Error.Validation("Settings.CurrencyCodeInvalid", "Currency code must be between 1 and 10 characters.");
        }

        if (string.IsNullOrWhiteSpace(trimmedSymbol) || trimmedSymbol.Length > 5)
        {
            return Error.Validation("Settings.CurrencySymbolInvalid", "Currency symbol must be between 1 and 5 characters.");
        }

        BusinessName = trimmedName;
        Address = string.IsNullOrWhiteSpace(address) ? null : address.Trim();
        Phone = string.IsNullOrWhiteSpace(phone) ? null : phone.Trim();
        CurrencyCode = trimmedCode;
        CurrencySymbol = trimmedSymbol;
        TaxEnabled = taxEnabled;
        DefaultTaxRatePercent = taxEnabled ? defaultTaxRate.Percent : 0m;
        UiLanguage = uiLanguage;
        ThemeMode = themeMode;
        AutoBackupOnExit = autoBackupOnExit;
        BackupFolderPath = string.IsNullOrWhiteSpace(backupFolderPath) ? null : backupFolderPath.Trim();

        return Result.Success();
    }

    public void MarkBackupCompleted(DateTimeOffset completedAtUtc)
    {
        LastBackupAtUtc = completedAtUtc;
    }
}
