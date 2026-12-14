using MiniTrade.Domain.ValueObjects;

namespace MiniTrade.Domain.Tests;

public sealed class MoneyTests
{
    [Fact]
    public void FromDecimal_RoundsMidpointAwayFromZero()
    {
        Assert.Equal(1006, Money.FromDecimal(10.055m).MinorUnits);
        Assert.Equal(-1006, Money.FromDecimal(-10.055m).MinorUnits);
        Assert.Equal(10.06m, Money.FromDecimal(10.055m).ToDecimal());
    }

    [Fact]
    public void ArithmeticOperators_PreserveExactMinorUnits()
    {
        var a = Money.FromDecimal(12.34m);
        var b = Money.FromDecimal(7.66m);

        Assert.Equal(20.00m, (a + b).ToDecimal());
        Assert.Equal(4.68m, (a - b).ToDecimal());
        Assert.Equal(18.51m, a.Multiply(1.5m).ToDecimal());
    }
}
