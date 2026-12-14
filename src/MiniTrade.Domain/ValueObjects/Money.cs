namespace MiniTrade.Domain.ValueObjects;

/// <summary>
/// Represents an exact monetary amount stored in integer minor units (e.g., cents)
/// to avoid floating-point rounding drift in SQLite and financial calculations.
/// </summary>
public readonly record struct Money : IComparable<Money>
{
    private const decimal Scale = 100m;

    public long MinorUnits { get; }

    private Money(long minorUnits)
    {
        MinorUnits = minorUnits;
    }

    public static Money Zero => new(0);

    public bool IsNegative => MinorUnits < 0;
    public bool IsZero => MinorUnits == 0;
    public bool IsPositive => MinorUnits > 0;

    public static Money FromMinorUnits(long minorUnits) => new(minorUnits);

    public static Money FromDecimal(decimal amount)
    {
        var scaled = Math.Round(amount * Scale, 0, MidpointRounding.AwayFromZero);
        return new Money(checked((long)scaled));
    }

    public decimal ToDecimal() => MinorUnits / Scale;

    public Money Multiply(decimal factor)
    {
        var scaled = Math.Round(MinorUnits * factor, 0, MidpointRounding.AwayFromZero);
        return new Money(checked((long)scaled));
    }

    public int CompareTo(Money other) => MinorUnits.CompareTo(other.MinorUnits);

    public static Money operator +(Money left, Money right) => new(checked(left.MinorUnits + right.MinorUnits));
    public static Money operator -(Money left, Money right) => new(checked(left.MinorUnits - right.MinorUnits));
    public static Money operator -(Money value) => new(checked(-value.MinorUnits));

    public static bool operator <(Money left, Money right) => left.MinorUnits < right.MinorUnits;
    public static bool operator <=(Money left, Money right) => left.MinorUnits <= right.MinorUnits;
    public static bool operator >(Money left, Money right) => left.MinorUnits > right.MinorUnits;
    public static bool operator >=(Money left, Money right) => left.MinorUnits >= right.MinorUnits;

    public override string ToString() => ToDecimal().ToString("0.00", System.Globalization.CultureInfo.InvariantCulture);
}
