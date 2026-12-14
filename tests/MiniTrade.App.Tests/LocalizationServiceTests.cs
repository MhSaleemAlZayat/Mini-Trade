using System.Windows;
using MiniTrade.App.Services;
using MiniTrade.Domain.Enums;

namespace MiniTrade.App.Tests;

public sealed class LocalizationServiceTests
{
    [Fact]
    public void SetLanguage_UpdatesFlowDirectionAndRaisesEvent()
    {
        var svc = new LocalizationService();
        var changedCount = 0;
        svc.LanguageChanged += (_, _) => changedCount++;

        Assert.Equal(FlowDirection.LeftToRight, svc.CurrentFlowDirection);

        svc.SetLanguage(AppLanguage.Ar);
        Assert.Equal(AppLanguage.Ar, svc.CurrentLanguage);
        Assert.Equal(FlowDirection.RightToLeft, svc.CurrentFlowDirection);

        svc.ToggleLanguage();
        Assert.Equal(AppLanguage.En, svc.CurrentLanguage);
        Assert.Equal(FlowDirection.LeftToRight, svc.CurrentFlowDirection);
        Assert.Equal(2, changedCount);
    }
}
