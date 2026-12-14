using MiniTrade.Domain.Common;

namespace MiniTrade.Domain.ValueObjects;

/// <summary>
/// Validated name for user-defined Categories and Item Types (1-80 chars).
/// </summary>
public readonly record struct TagName
{
    public const int MaxLength = 80;

    public string Value { get; }
    public string Normalized => Value.ToUpperInvariant();

    private TagName(string value)
    {
        Value = value;
    }

    public static Result<TagName> Create(string? raw)
    {
        var trimmed = raw?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(trimmed) || trimmed.Length > MaxLength)
        {
            return Error.Validation("Catalog.NameInvalid", $"Name must be between 1 and {MaxLength} characters.");
        }

        return new TagName(trimmed);
    }
}
