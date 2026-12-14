using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.DependencyInjection;
using MiniTrade.App.Services;
using MiniTrade.Application.Features.Auth;
using Wpf.Ui.Controls;

namespace MiniTrade.App.ViewModels;

public sealed partial class LoginViewModel : ObservableObject
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly CurrentUserSession _session;
    private readonly ILocalizationService _localization;
    private readonly IThemeService _theme;

    [ObservableProperty] private string _username = string.Empty;
    [ObservableProperty] private string _password = string.Empty;
    [ObservableProperty] private string? _errorMessage;
    [ObservableProperty] private bool _isBusy;

    public LoginViewModel(
        IServiceScopeFactory scopeFactory,
        CurrentUserSession session,
        ILocalizationService localization,
        IThemeService theme)
    {
        _scopeFactory = scopeFactory;
        _session = session;
        _localization = localization;
        _theme = theme;
        _localization.LanguageChanged += (_, _) => OnPropertyChanged(nameof(FlowDirection));
        _theme.ThemeChanged += (_, _) => OnPropertyChanged(nameof(ThemeIcon));
    }

    public FlowDirection FlowDirection => _localization.CurrentFlowDirection;
    public SymbolRegular ThemeIcon => _theme.CurrentThemeIcon;

    public event EventHandler? LoginSucceeded;

    [RelayCommand]
    private void ToggleLanguage()
    {
        _localization.ToggleLanguage();
    }

    [RelayCommand]
    private void CycleTheme()
    {
        _theme.CycleTheme();
    }

    [RelayCommand]
    private async Task SignInAsync()
    {
        ErrorMessage = null;
        IsBusy = true;

        try
        {
            await using var scope = _scopeFactory.CreateAsyncScope();
            var handler = scope.ServiceProvider.GetRequiredService<LoginHandler>();

            var result = await handler.HandleAsync(new LoginCommand(Username, Password), CancellationToken.None);
            if (result.IsFailure)
            {
                ErrorMessage = _localization.TranslateError(result.Error);
                return;
            }

            _session.SignIn(result.Value);
            Password = string.Empty;
            LoginSucceeded?.Invoke(this, EventArgs.Empty);
        }
        finally
        {
            IsBusy = false;
        }
    }
}
