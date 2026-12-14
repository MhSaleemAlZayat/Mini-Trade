using MiniTrade.Domain.Enums;

namespace MiniTrade.Application.DTOs;

public sealed record AppSettingsDto(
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
    DateTimeOffset? LastBackupAtUtc,
    AppThemeMode ThemeMode = AppThemeMode.System);

public sealed record SystemHealthDto(
    bool IsHealthy,
    bool DatabaseConnected,
    bool IntegrityCheckPassed,
    string SchemaVersion,
    long DatabaseSizeBytes,
    bool BackupFolderWritable,
    bool ArabicPdfFontAvailable,
    DateTimeOffset? LastBackupAtUtc,
    string LogsFolderPath);
