using MiniTrade.App.Services;
using MiniTrade.Domain.Enums;
using Wpf.Ui.Controls;

namespace MiniTrade.App.Tests;

public sealed class ThemeServiceTests
{
    [Fact]
    public void CycleTheme_TransitionsSystemLightDarkAndUpdatesIcons()
    {
        var svc = new ThemeService();
        var events = 0;
        svc.ThemeChanged += (_, _) => events++;

        Assert.Equal(AppThemeMode.System, svc.CurrentTheme);
        Assert.Equal(SymbolRegular.Desktop24, svc.CurrentThemeIcon);

        svc.CycleTheme();
        Assert.Equal(AppThemeMode.Light, svc.CurrentTheme);
        Assert.Equal(SymbolRegular.WeatherSunny24, svc.CurrentThemeIcon);

        svc.CycleTheme();
        Assert.Equal(AppThemeMode.Dark, svc.CurrentTheme);
        Assert.Equal(SymbolRegular.WeatherMoon24, svc.CurrentThemeIcon);

        svc.CycleTheme();
        Assert.Equal(AppThemeMode.System, svc.CurrentTheme);
        Assert.Equal(SymbolRegular.Desktop24, svc.CurrentThemeIcon);
        Assert.Equal(3, events);
    }
}
