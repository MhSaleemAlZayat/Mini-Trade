using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.DependencyInjection;
using MiniTrade.App.Services;
using MiniTrade.Domain.Enums;
using Wpf.Ui.Controls;

namespace MiniTrade.App.ViewModels;

public sealed partial class MainViewModel : ObservableObject
{
    private readonly IServiceProvider _services;
    private readonly CurrentUserSession _session;
    private readonly ILocalizationService _localization;
    private readonly IThemeService _theme;

    [ObservableProperty] private NavigationSection _selectedSection = NavigationSection.Dashboard;
    [ObservableProperty] private object? _currentContent;
    [ObservableProperty] private bool _isMenuExpanded = true;

    public MainViewModel(
        IServiceProvider services,
        CurrentUserSession session,
        ILocalizationService localization,
        IThemeService theme)
    {
        _services = services;
        _session = session;
        _localization = localization;
        _theme = theme;

        _localization.LanguageChanged += (_, _) =>
        {
            OnPropertyChanged(nameof(FlowDirection));
            OnPropertyChanged(nameof(RoleLabel));
            OnPropertyChanged(nameof(ThemeLabel));
        };

        _theme.ThemeChanged += (_, _) =>
        {
            OnPropertyChanged(nameof(ThemeIcon));
            OnPropertyChanged(nameof(ThemeLabel));
        };
    }

    public FlowDirection FlowDirection => _localization.CurrentFlowDirection;
    public SymbolRegular ThemeIcon => _theme.CurrentThemeIcon;
    public string ThemeLabel => _theme.CurrentTheme switch
    {
        AppThemeMode.Light => _localization.GetString("Theme.Light", "Light"),
        AppThemeMode.Dark => _localization.GetString("Theme.Dark", "Dark"),
        _ => _localization.GetString("Theme.System", "System")
    };
    public string Username => _session.Username ?? string.Empty;
    public string RoleLabel => _session.Role == UserRole.Admin
        ? _localization.GetString("Common.Admin", "Admin")
        : _localization.GetString("Common.Staff", "Staff");

    public event EventHandler? SignOutRequested;

    public Task InitializeAsync() => NavigateAsync(NavigationSection.Dashboard);

    [RelayCommand]
    private async Task NavigateAsync(NavigationSection section)
    {
        SelectedSection = section;

        switch (section)
        {
            case NavigationSection.Dashboard:
                var dashVm = _services.GetRequiredService<DashboardViewModel>();
                dashVm.NavigationRequested += (_, target) => _ = NavigateAsync(target);
                await dashVm.RefreshAsync();
                CurrentContent = dashVm;
                break;

            case NavigationSection.Inventory:
                var invVm = _services.GetRequiredService<InventoryViewModel>();
                await invVm.InitializeAsync();
                CurrentContent = invVm;
                break;

            case NavigationSection.Contacts:
                var contactsVm = _services.GetRequiredService<ContactsViewModel>();
                await contactsVm.InitializeAsync();
                CurrentContent = contactsVm;
                break;

            case NavigationSection.Purchases:
                var purchasesVm = _services.GetRequiredService<PurchasesViewModel>();
                await purchasesVm.InitializeAsync();
                CurrentContent = purchasesVm;
                break;

            case NavigationSection.Manufacturing:
                var mfgVm = _services.GetRequiredService<ManufacturingViewModel>();
                await mfgVm.InitializeAsync();
                CurrentContent = mfgVm;
                break;

            case NavigationSection.Sales:
                var salesVm = _services.GetRequiredService<SalesViewModel>();
                await salesVm.InitializeAsync();
                CurrentContent = salesVm;
                break;

            case NavigationSection.Payments:
                var paymentsVm = _services.GetRequiredService<PaymentsViewModel>();
                await paymentsVm.InitializeAsync();
                CurrentContent = paymentsVm;
                break;

            case NavigationSection.Reports:
                var reportsVm = _services.GetRequiredService<ReportsViewModel>();
                await reportsVm.InitializeAsync();
                CurrentContent = reportsVm;
                break;

            case NavigationSection.Users:
                var usersVm = _services.GetRequiredService<UsersViewModel>();
                await usersVm.LoadAsync();
                CurrentContent = usersVm;
                break;

            case NavigationSection.Settings:
                var settingsVm = _services.GetRequiredService<SettingsViewModel>();
                settingsVm.DatabaseRestored += (_, _) => SignOut();
                await settingsVm.LoadAsync();
                CurrentContent = settingsVm;
                break;

            case NavigationSection.Diagnostics:
                var diagVm = _services.GetRequiredService<DiagnosticsViewModel>();
                await diagVm.RefreshAsync();
                CurrentContent = diagVm;
                break;

            default:
                CurrentContent = new ModulePlaceholderViewModel(section);
                break;
        }
    }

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
    private void ToggleMenu()
    {
        IsMenuExpanded = !IsMenuExpanded;
    }

    [RelayCommand]
    private void SignOut()
    {
        _session.SignOut();
        SignOutRequested?.Invoke(this, EventArgs.Empty);
    }
}
