using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.DependencyInjection;
using MiniTrade.App.Services;
using MiniTrade.Application.Abstractions.Security;
using MiniTrade.Application.Features.Settings;
using MiniTrade.Domain.Enums;

namespace MiniTrade.App.ViewModels;

public sealed partial class SettingsViewModel : ObservableObject
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ICurrentUserService _currentUser;
    private readonly ILocalizationService _localization;
    private readonly IThemeService _theme;
    private readonly IDialogService _dialogs;

    [ObservableProperty] private string _businessName = string.Empty;
    [ObservableProperty] private string _address = string.Empty;
    [ObservableProperty] private string _phone = string.Empty;
    [ObservableProperty] private string _currencyCode = "USD";
    [ObservableProperty] private string _currencySymbol = "$";
    [ObservableProperty] private bool _taxEnabled;
    [ObservableProperty] private string _defaultTaxRateText = "0";
    [ObservableProperty] private AppLanguage _uiLanguage = AppLanguage.En;
    [ObservableProperty] private AppThemeMode _themeMode = AppThemeMode.System;
    [ObservableProperty] private bool _autoBackupOnExit;
    [ObservableProperty] private string _backupFolderPath = string.Empty;
    [ObservableProperty] private string? _statusMessage;
    [ObservableProperty] private bool _isError;

    public SettingsViewModel(
        IServiceScopeFactory scopeFactory,
        ICurrentUserService currentUser,
        ILocalizationService localization,
        IThemeService theme,
        IDialogService dialogs)
    {
        _scopeFactory = scopeFactory;
        _currentUser = currentUser;
        _localization = localization;
        _theme = theme;
        _dialogs = dialogs;
    }

    public bool IsAdmin => _currentUser.Role == UserRole.Admin;
    public IReadOnlyList<AppLanguage> AvailableLanguages { get; } = [AppLanguage.En, AppLanguage.Ar];
    public IReadOnlyList<AppThemeMode> AvailableThemes { get; } = [AppThemeMode.System, AppThemeMode.Light, AppThemeMode.Dark];

    public event EventHandler? DatabaseRestored;

    [RelayCommand]
    public async Task LoadAsync()
    {
        StatusMessage = null;
        IsError = false;

        await using var scope = _scopeFactory.CreateAsyncScope();
        var handler = scope.ServiceProvider.GetRequiredService<GetAppSettingsHandler>();
        var result = await handler.HandleAsync(new GetAppSettingsQuery(), CancellationToken.None);
        if (result.IsFailure)
        {
            StatusMessage = _localization.TranslateError(result.Error);
            IsError = true;
            return;
        }

        var s = result.Value;
        BusinessName = s.BusinessName;
        Address = s.Address ?? string.Empty;
        Phone = s.Phone ?? string.Empty;
        CurrencyCode = s.CurrencyCode;
        CurrencySymbol = s.CurrencySymbol;
        TaxEnabled = s.TaxEnabled;
        DefaultTaxRateText = s.DefaultTaxRatePercent.ToString("0.##", CultureInfo.InvariantCulture);
        UiLanguage = s.UiLanguage;
        ThemeMode = s.ThemeMode;
        AutoBackupOnExit = s.AutoBackupOnExit;
        BackupFolderPath = s.BackupFolderPath ?? string.Empty;
    }

    [RelayCommand]
    private void BrowseBackupFolder()
    {
        var selected = _dialogs.BrowseFolder(BackupFolderPath);
        if (!string.IsNullOrWhiteSpace(selected))
        {
            BackupFolderPath = selected;
        }
    }

    [RelayCommand]
    private async Task SaveAsync()
    {
        StatusMessage = null;
        IsError = false;

        if (!decimal.TryParse(DefaultTaxRateText, NumberStyles.Number, CultureInfo.InvariantCulture, out var rate))
        {
            StatusMessage = _localization.GetString("Error.Tax.RateRange", "Tax rate must be between 0 and 100.");
            IsError = true;
            return;
        }

        await using var scope = _scopeFactory.CreateAsyncScope();
        var handler = scope.ServiceProvider.GetRequiredService<UpdateAppSettingsHandler>();
        var result = await handler.HandleAsync(
            new UpdateAppSettingsCommand(
                BusinessName,
                Address,
                Phone,
                CurrencyCode,
                CurrencySymbol,
                TaxEnabled,
                rate,
                UiLanguage,
                AutoBackupOnExit,
                BackupFolderPath,
                ThemeMode),
            CancellationToken.None);

        if (result.IsFailure)
        {
            StatusMessage = _localization.TranslateError(result.Error);
            IsError = true;
            return;
        }

        _localization.SetLanguage(result.Value.UiLanguage);
        _theme.SetTheme(result.Value.ThemeMode);
        StatusMessage = _localization.GetString("Common.SavedSuccess", "Changes saved successfully.");
    }

    [RelayCommand]
    private async Task BackupNowAsync()
    {
        StatusMessage = null;
        IsError = false;

        var defaultName = $"minitrade-backup-{DateTime.UtcNow:yyyyMMdd-HHmmss}.db";
        var destPath = _dialogs.SaveFile(defaultName, "SQLite Database (*.db)|*.db", BackupFolderPath);
        if (string.IsNullOrWhiteSpace(destPath))
        {
            return;
        }

        await using var scope = _scopeFactory.CreateAsyncScope();
        var handler = scope.ServiceProvider.GetRequiredService<BackupDatabaseHandler>();
        var result = await handler.HandleAsync(new BackupDatabaseCommand(destPath), CancellationToken.None);
        if (result.IsFailure)
        {
            StatusMessage = _localization.TranslateError(result.Error);
            IsError = true;
            return;
        }

        StatusMessage = $"{_localization.GetString("Settings.BackupSuccess", "Backup saved.")} ({result.Value.FilePath})";
    }

    [RelayCommand]
    private async Task RestoreNowAsync()
    {
        StatusMessage = null;
        IsError = false;

        var sourcePath = _dialogs.OpenFile("SQLite Database (*.db)|*.db", BackupFolderPath);
        if (string.IsNullOrWhiteSpace(sourcePath))
        {
            return;
        }

        await using var scope = _scopeFactory.CreateAsyncScope();
        var validate = scope.ServiceProvider.GetRequiredService<ValidateBackupHandler>();
        var preview = await validate.HandleAsync(new ValidateBackupQuery(sourcePath), CancellationToken.None);
        if (preview.IsFailure)
        {
            StatusMessage = _localization.TranslateError(preview.Error);
            IsError = true;
            return;
        }

        if (!preview.Value.IsCompatible)
        {
            StatusMessage = _localization.GetString("Error.Backup.IncompatibleSchema", "Incompatible backup version.");
            IsError = true;
            return;
        }

        var confirmed = _dialogs.Confirm(
            _localization.GetString("Settings.RestoreConfirmMessage", "Restore database and return to Login?"),
            _localization.GetString("Settings.RestoreConfirmTitle", "Confirm Restore"));

        if (!confirmed)
        {
            return;
        }

        var restore = scope.ServiceProvider.GetRequiredService<RestoreDatabaseHandler>();
        var result = await restore.HandleAsync(new RestoreDatabaseCommand(sourcePath), CancellationToken.None);
        if (result.IsFailure)
        {
            StatusMessage = _localization.TranslateError(result.Error);
            IsError = true;
            return;
        }

        _dialogs.ShowInfo(_localization.GetString("Settings.RestoreSuccess", "Database restored. Please sign in again."));
        DatabaseRestored?.Invoke(this, EventArgs.Empty);
    }
}
