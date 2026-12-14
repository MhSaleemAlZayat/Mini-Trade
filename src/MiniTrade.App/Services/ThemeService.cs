using System.Windows;
using MiniTrade.Domain.Enums;
using Wpf.Ui.Appearance;
using Wpf.Ui.Controls;

namespace MiniTrade.App.Services;

public interface IThemeService
{
    AppThemeMode CurrentTheme { get; }
    SymbolRegular CurrentThemeIcon { get; }
    event EventHandler? ThemeChanged;

    void SetTheme(AppThemeMode mode);
    void CycleTheme();
    void AttachWindow(Window window);
}

public sealed class ThemeService : IThemeService
{
    private readonly Dictionary<Window, bool> _trackedWindows = [];

    public AppThemeMode CurrentTheme { get; private set; } = AppThemeMode.System;

    public SymbolRegular CurrentThemeIcon => CurrentTheme switch
    {
        AppThemeMode.Light => SymbolRegular.WeatherSunny24,
        AppThemeMode.Dark => SymbolRegular.WeatherMoon24,
        _ => SymbolRegular.Desktop24
    };

    public event EventHandler? ThemeChanged;

    public void SetTheme(AppThemeMode mode)
    {
        CurrentTheme = mode;
        ApplyThemeToRuntime();
        ThemeChanged?.Invoke(this, EventArgs.Empty);
    }

    public void CycleTheme()
    {
        var next = CurrentTheme switch
        {
            AppThemeMode.System => AppThemeMode.Light,
            AppThemeMode.Light => AppThemeMode.Dark,
            _ => AppThemeMode.System
        };

        SetTheme(next);
    }

    public void AttachWindow(Window window)
    {
        if (_trackedWindows.ContainsKey(window))
        {
            SyncWindowWatcher(window);
            return;
        }

        _trackedWindows[window] = false;
        window.Loaded += (_, _) => SyncWindowWatcher(window);
        window.Closed += (_, _) => DetachWindow(window);

        if (window.IsLoaded)
        {
            SyncWindowWatcher(window);
        }
    }

    private void ApplyThemeToRuntime()
    {
        if (System.Windows.Application.Current is null)
        {
            return;
        }

        var targetTheme = ResolveApplicationTheme(CurrentTheme);
        ApplicationThemeManager.Apply(targetTheme, WindowBackdropType.Mica, updateAccent: true);

        foreach (var window in _trackedWindows.Keys.ToList())
        {
            SyncWindowWatcher(window);
        }
    }

    private void SyncWindowWatcher(Window window)
    {
        if (System.Windows.Application.Current is null ||
            !_trackedWindows.TryGetValue(window, out var isWatched) ||
            !window.IsLoaded ||
            PresentationSource.FromVisual(window) is null)
        {
            return;
        }

        if (CurrentTheme == AppThemeMode.System)
        {
            if (!isWatched)
            {
                SystemThemeWatcher.Watch(window, WindowBackdropType.Mica, updateAccents: true);
                _trackedWindows[window] = true;
            }
        }
        else if (isWatched)
        {
            SystemThemeWatcher.UnWatch(window);
            _trackedWindows[window] = false;
        }
    }

    private void DetachWindow(Window window)
    {
        if (_trackedWindows.Remove(window, out var isWatched) &&
            isWatched &&
            window.IsLoaded &&
            PresentationSource.FromVisual(window) is not null)
        {
            SystemThemeWatcher.UnWatch(window);
        }
    }

    private static ApplicationTheme ResolveApplicationTheme(AppThemeMode mode)
    {
        if (mode == AppThemeMode.Light) return ApplicationTheme.Light;
        if (mode == AppThemeMode.Dark) return ApplicationTheme.Dark;

        var sys = ApplicationThemeManager.GetSystemTheme();
        return sys is SystemTheme.Dark or SystemTheme.HCBlack or SystemTheme.Glow or SystemTheme.CapturedMotion
            ? ApplicationTheme.Dark
            : ApplicationTheme.Light;
    }
}
