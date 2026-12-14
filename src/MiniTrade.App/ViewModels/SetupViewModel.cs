using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.DependencyInjection;
using MiniTrade.App.Services;
using MiniTrade.Application.Features.Auth;
using MiniTrade.Domain.Enums;
using Wpf.Ui.Controls;

namespace MiniTrade.App.ViewModels;

public sealed partial class SetupViewModel : ObservableObject
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILocalizationService _localization;
    private readonly IThemeService _theme;

    [ObservableProperty] private string _username = string.Empty;
    [ObservableProperty] private string _password = string.Empty;
    [ObservableProperty] private string _confirmPassword = string.Empty;
    [ObservableProperty] private string _businessName = string.Empty;
    [ObservableProperty] private string _currencyCode = "USD";
    [ObservableProperty] private string _currencySymbol = "$";
    [ObservableProperty] private AppLanguage _selectedLanguage;
    [ObservableProperty] private string? _errorMessage;
    [ObservableProperty] private bool _isBusy;

    public SetupViewModel(IServiceScopeFactory scopeFactory, ILocalizationService localization, IThemeService theme)
    {
        _scopeFactory = scopeFactory;
        _localization = localization;
        _theme = theme;
        _selectedLanguage = localization.CurrentLanguage;
        _localization.LanguageChanged += (_, _) => OnPropertyChanged(nameof(FlowDirection));
        _theme.ThemeChanged += (_, _) => OnPropertyChanged(nameof(ThemeIcon));
    }

    public FlowDirection FlowDirection => _localization.CurrentFlowDirection;
    public SymbolRegular ThemeIcon => _theme.CurrentThemeIcon;
    public IReadOnlyList<AppLanguage> AvailableLanguages { get; } = [AppLanguage.En, AppLanguage.Ar];

    public event EventHandler? SetupCompleted;

    [RelayCommand]
    private void CycleTheme() => _theme.CycleTheme();

    partial void OnSelectedLanguageChanged(AppLanguage value)
    {
        _localization.SetLanguage(value);
    }

    [RelayCommand]
    private async Task CreateAdminAsync()
    {
        ErrorMessage = null;

        if (!string.Equals(Password, ConfirmPassword, StringComparison.Ordinal))
        {
            ErrorMessage = _localization.GetString("Setup.PasswordMismatch", "Passwords do not match.");
            return;
        }

        IsBusy = true;
        try
        {
            await using var scope = _scopeFactory.CreateAsyncScope();
            var handler = scope.ServiceProvider.GetRequiredService<CreateInitialAdminHandler>();

            var result = await handler.HandleAsync(
                new CreateInitialAdminCommand(
                    Username,
                    Password,
                    BusinessName,
                    CurrencyCode,
                    CurrencySymbol,
                    SelectedLanguage),
                CancellationToken.None);

            if (result.IsFailure)
            {
                ErrorMessage = _localization.TranslateError(result.Error);
                return;
            }

            SetupCompleted?.Invoke(this, EventArgs.Empty);
        }
        finally
        {
            IsBusy = false;
        }
    }
}
