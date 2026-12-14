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
    private readonly IDialogService _dialogs;

    [ObservableProperty] private string _businessName = string.Empty;
    [ObservableProperty] private string _address = string.Empty;
    [ObservableProperty] private string _phone = string.Empty;
    [ObservableProperty] private string _currencyCode = "USD";
    [ObservableProperty] private string _currencySymbol = "$";
    [ObservableProperty] private bool _taxEnabled;
    [ObservableProperty] private string _defaultTaxRateText = "0";
    [ObservableProperty] private AppLanguage _uiLanguage = AppLanguage.En;
    [ObservableProperty] private bool _autoBackupOnExit;
    [ObservableProperty] private string _backupFolderPath = string.Empty;
    [ObservableProperty] private string? _statusMessage;
    [ObservableProperty] private bool _isError;

    public SettingsViewModel(
        IServiceScopeFactory scopeFactory,
        ICurrentUserService currentUser,
        ILocalizationService localization,
        IDialogService dialogs)
    {
        _scopeFactory = scopeFactory;
        _currentUser = currentUser;
        _localization = localization;
        _dialogs = dialogs;
    }

    public bool IsAdmin => _currentUser.Role == UserRole.Admin;
    public IReadOnlyList<AppLanguage> AvailableLanguages { get; } = [AppLanguage.En, AppLanguage.Ar];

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
                BackupFolderPath),
            CancellationToken.None);

        if (result.IsFailure)
        {
            StatusMessage = _localization.TranslateError(result.Error);
            IsError = true;
            return;
        }

        _localization.SetLanguage(result.Value.UiLanguage);
        StatusMessage = _localization.GetString("Common.SavedSuccess", "Changes saved successfully.");
    }
}
