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
    private readonly List<WeakReference<Window>> _trackedWindows = [];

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
        _trackedWindows.RemoveAll(r => !r.TryGetTarget(out _));
        _trackedWindows.Add(new WeakReference<Window>(window));

        if (System.Windows.Application.Current is null)
        {
            return;
        }

        if (CurrentTheme == AppThemeMode.System)
        {
            SystemThemeWatcher.Watch(window, WindowBackdropType.Mica, updateAccents: true);
        }
        else
        {
            SystemThemeWatcher.UnWatch(window);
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

        _trackedWindows.RemoveAll(r => !r.TryGetTarget(out _));
        foreach (var weak in _trackedWindows)
        {
            if (!weak.TryGetTarget(out var window))
            {
                continue;
            }

            if (CurrentTheme == AppThemeMode.System)
            {
                SystemThemeWatcher.Watch(window, WindowBackdropType.Mica, updateAccents: true);
            }
            else
            {
                SystemThemeWatcher.UnWatch(window);
            }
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
