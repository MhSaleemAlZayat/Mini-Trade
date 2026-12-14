using MiniTrade.Domain.ValueObjects;

namespace MiniTrade.Domain.Tests;

public sealed class ValueObjectTests
{
    [Theory]
    [InlineData("ab")]
    [InlineData("  ")]
    [InlineData("invalid user")]
    [InlineData("user@name")]
    public void Username_InvalidInputs_ReturnValidationFailure(string raw)
    {
        var result = Username.Create(raw);

        Assert.True(result.IsFailure);
    }

    [Fact]
    public void Username_ValidInput_TrimsAndNormalizes()
    {
        var result = Username.Create("  Saleem_01  ");

        Assert.True(result.IsSuccess);
        Assert.Equal("Saleem_01", result.Value.Value);
        Assert.Equal("SALEEM_01", result.Value.Normalized);
    }

    [Theory]
    [InlineData(-0.01)]
    [InlineData(100.01)]
    public void TaxRate_OutOfRange_ReturnsFailure(decimal percent)
    {
        var result = TaxRate.Create(percent);

        Assert.True(result.IsFailure);
    }

    [Fact]
    public void TaxRate_ValidRange_RoundsToTwoDecimals()
    {
        var result = TaxRate.Create(14.556m);

        Assert.True(result.IsSuccess);
        Assert.Equal(14.56m, result.Value.Percent);
    }
}
