using System.Windows;
using MiniTrade.Domain.Common;
using MiniTrade.Domain.Enums;

namespace MiniTrade.App.Services;

public interface ILocalizationService
{
    AppLanguage CurrentLanguage { get; }
    FlowDirection CurrentFlowDirection { get; }
    event EventHandler? LanguageChanged;

    void SetLanguage(AppLanguage language);
    void ToggleLanguage();
    string GetString(string key, string? fallback = null);
    string TranslateError(Error error);
}
