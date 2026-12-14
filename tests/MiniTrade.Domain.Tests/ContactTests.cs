using MiniTrade.Domain.Entities;

namespace MiniTrade.Domain.Tests;

public sealed class ContactTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 14, 5, 0, 0, TimeSpan.Zero);

    [Fact]
    public void StoreCreate_TrimsAndNormalizesName()
    {
        var result = Store.Create("  Al-Noor Electrical  ", "0100123", "Cairo", "Main supplier", Now);

        Assert.True(result.IsSuccess);
        Assert.Equal("Al-Noor Electrical", result.Value.Name);
        Assert.Equal("AL-NOOR ELECTRICAL", result.Value.NormalizedName);
        Assert.True(result.Value.IsActive);
    }

    [Fact]
    public void ClientCreate_WithBlankName_ReturnsValidationFailure()
    {
        var result = Client.Create("   ", null, null, null, Now);

        Assert.True(result.IsFailure);
        Assert.Equal("Contacts.NameInvalid", result.Error.Code);
    }
}
