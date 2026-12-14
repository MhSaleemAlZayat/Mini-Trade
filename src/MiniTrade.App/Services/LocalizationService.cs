using System.Globalization;
using System.Windows;
using MiniTrade.Domain.Common;
using MiniTrade.Domain.Enums;

namespace MiniTrade.App.Services;

public sealed class LocalizationService : ILocalizationService
{
    private const string EnUri = "pack://application:,,,/MiniTrade.App;component/Resources/Strings/Strings.en.xaml";
    private const string ArUri = "pack://application:,,,/MiniTrade.App;component/Resources/Strings/Strings.ar.xaml";

    private ResourceDictionary? _activeDictionary;

    public AppLanguage CurrentLanguage { get; private set; } = AppLanguage.En;
    public FlowDirection CurrentFlowDirection =>
        CurrentLanguage == AppLanguage.Ar ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;

    public event EventHandler? LanguageChanged;

    public void SetLanguage(AppLanguage language)
    {
        CurrentLanguage = language;

        var uiCulture = language == AppLanguage.Ar
            ? CultureInfo.GetCultureInfo("ar-EG")
            : CultureInfo.GetCultureInfo("en-US");

        CultureInfo.CurrentUICulture = uiCulture;
        CultureInfo.DefaultThreadCurrentUICulture = uiCulture;

        var app = System.Windows.Application.Current;
        if (app is not null)
        {
            var dictUri = new Uri(language == AppLanguage.Ar ? ArUri : EnUri, UriKind.Absolute);
            var newDictionary = new ResourceDictionary { Source = dictUri };

            if (_activeDictionary is not null)
            {
                app.Resources.MergedDictionaries.Remove(_activeDictionary);
            }
            else
            {
                var existing = app.Resources.MergedDictionaries
                    .FirstOrDefault(d => d.Source?.OriginalString.Contains("Resources/Strings/Strings.", StringComparison.OrdinalIgnoreCase) == true);
                if (existing is not null)
                {
                    app.Resources.MergedDictionaries.Remove(existing);
                }
            }

            app.Resources.MergedDictionaries.Add(newDictionary);
            _activeDictionary = newDictionary;
        }

        LanguageChanged?.Invoke(this, EventArgs.Empty);
    }

    public void ToggleLanguage()
    {
        SetLanguage(CurrentLanguage == AppLanguage.En ? AppLanguage.Ar : AppLanguage.En);
    }

    public string GetString(string key, string? fallback = null)
    {
        var app = System.Windows.Application.Current;
        if (app is not null && app.TryFindResource(key) is string found)
        {
            return found;
        }

        return fallback ?? key;
    }

    public string TranslateError(Error error)
    {
        var key = $"Error.{error.Code}";
        var localized = GetString(key, error.Message);
        return string.IsNullOrWhiteSpace(localized) ? error.Message : localized;
    }
}
