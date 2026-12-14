using MiniTrade.Domain.Common;

namespace MiniTrade.Domain.ValueObjects;

/// <summary>
/// Validated percentage tax rate between 0 and 100 inclusive.
/// </summary>
public readonly record struct TaxRate
{
    public decimal Percent { get; }

    private TaxRate(decimal percent)
    {
        Percent = percent;
    }

    public static TaxRate Zero => new(0m);

    public static Result<TaxRate> Create(decimal percent)
    {
        if (percent < 0m || percent > 100m)
        {
            return Error.Validation(
                "Tax.RateRange",
                "Tax rate percentage must be between 0 and 100.");
        }

        return new TaxRate(Math.Round(percent, 2, MidpointRounding.AwayFromZero));
    }
}
