using MiniTrade.Domain.Common;

namespace MiniTrade.Domain.ValueObjects;

/// <summary>
/// Validated Stock Keeping Unit identifier (1-40 chars).
/// </summary>
public readonly record struct Sku
{
    public const int MaxLength = 40;

    public string Value { get; }
    public string Normalized => Value.ToUpperInvariant();

    private Sku(string value)
    {
        Value = value;
    }

    public static Result<Sku> Create(string? raw)
    {
        var trimmed = raw?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(trimmed) || trimmed.Length > MaxLength)
        {
            return Error.Validation("Inventory.SkuInvalid", $"SKU must be between 1 and {MaxLength} characters.");
        }

        return new Sku(trimmed);
    }
}
