using MiniTrade.Domain.Entities;
using MiniTrade.Domain.Enums;
using MiniTrade.Domain.ValueObjects;

namespace MiniTrade.Domain.Tests;

public sealed class UserAndSettingsTests
{
    [Fact]
    public void UserCreate_WithValidFields_SucceedsAndDefaultsActive()
    {
        var username = Username.Create("admin").Value;
        var now = new DateTimeOffset(2026, 12, 14, 1, 0, 0, TimeSpan.Zero);

        var result = User.Create(username, "hashed", "salt", UserRole.Admin, now);

        Assert.True(result.IsSuccess);
        Assert.True(result.Value.IsActive);
        Assert.Equal("ADMIN", result.Value.NormalizedUsername);
        Assert.Equal(UserRole.Admin, result.Value.Role);
    }

    [Fact]
    public void AppSettings_WhenTaxDisabled_ForcesZeroDefaultTaxRate()
    {
        var rate = TaxRate.Create(15m).Value;

        var result = AppSettings.Create(
            "Mini Trade Shop",
            null,
            null,
            "usd",
            "$",
            taxEnabled: false,
            rate,
            AppLanguage.Ar);

        Assert.True(result.IsSuccess);
        Assert.Equal("USD", result.Value.CurrencyCode);
        Assert.Equal(0m, result.Value.DefaultTaxRatePercent);
        Assert.Equal(AppLanguage.Ar, result.Value.UiLanguage);
    }
}
