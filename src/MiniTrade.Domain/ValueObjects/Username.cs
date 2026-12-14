using System.Text.RegularExpressions;
using MiniTrade.Domain.Common;

namespace MiniTrade.Domain.ValueObjects;

/// <summary>
/// Validated local account username (3-32 chars: letters, digits, _, -, .).
/// </summary>
public readonly partial record struct Username
{
    public const int MinLength = 3;
    public const int MaxLength = 32;

    public string Value { get; }
    public string Normalized => Value.ToUpperInvariant();

    private Username(string value)
    {
        Value = value;
    }

    public static Result<Username> Create(string? raw)
    {
        var trimmed = raw?.Trim() ?? string.Empty;

        if (trimmed.Length < MinLength || trimmed.Length > MaxLength)
        {
            return Error.Validation(
                "Auth.UsernameLength",
                $"Username must be between {MinLength} and {MaxLength} characters.");
        }

        if (!AllowedPattern().IsMatch(trimmed))
        {
            return Error.Validation(
                "Auth.UsernameFormat",
                "Username may only contain letters, digits, '.', '-', and '_'.");
        }

        return new Username(trimmed);
    }

    [GeneratedRegex("^[a-zA-Z0-9_.-]+$", RegexOptions.CultureInvariant)]
    private static partial Regex AllowedPattern();
}
