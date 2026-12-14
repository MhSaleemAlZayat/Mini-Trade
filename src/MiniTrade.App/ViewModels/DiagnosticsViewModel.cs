using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.DependencyInjection;
using MiniTrade.App.Services;
using MiniTrade.Application.DTOs;
using MiniTrade.Application.Features.Settings;

namespace MiniTrade.App.ViewModels;

public sealed partial class DiagnosticsViewModel : ObservableObject
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILocalizationService _localization;
    private readonly IDialogService _dialogs;

    [ObservableProperty] private SystemHealthDto? _health;
    [ObservableProperty] private string? _errorMessage;

    public DiagnosticsViewModel(
        IServiceScopeFactory scopeFactory,
        ILocalizationService localization,
        IDialogService dialogs)
    {
        _scopeFactory = scopeFactory;
        _localization = localization;
        _dialogs = dialogs;
    }

    [RelayCommand]
    public async Task RefreshAsync()
    {
        ErrorMessage = null;

        await using var scope = _scopeFactory.CreateAsyncScope();
        var handler = scope.ServiceProvider.GetRequiredService<GetSystemHealthHandler>();
        var result = await handler.HandleAsync(new GetSystemHealthQuery(), CancellationToken.None);
        if (result.IsFailure)
        {
            ErrorMessage = _localization.TranslateError(result.Error);
            return;
        }

        Health = result.Value;
    }

    [RelayCommand]
    private void OpenLogsFolder()
    {
        if (!string.IsNullOrWhiteSpace(Health?.LogsFolderPath))
        {
            _dialogs.OpenFolderInExplorer(Health.LogsFolderPath);
        }
    }
}
