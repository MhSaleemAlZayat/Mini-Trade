using MiniTrade.Domain.Common;
using MiniTrade.Domain.ValueObjects;

namespace MiniTrade.Domain.Entities;

/// <summary>
/// User-defined product category (many-to-many with Items).
/// </summary>
public sealed class Category : Entity<Guid>
{
    private Category()
    {
    }

    private Category(
        Guid id,
        string name,
        string normalizedName,
        string? description,
        bool isActive,
        DateTimeOffset createdAtUtc) : base(id)
    {
        Name = name;
        NormalizedName = normalizedName;
        Description = description;
        IsActive = isActive;
        CreatedAtUtc = createdAtUtc;
    }

    public string Name { get; private set; } = string.Empty;
    public string NormalizedName { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public bool IsActive { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }

    public static Category Create(TagName name, string? description, DateTimeOffset createdAtUtc)
    {
        return new Category(
            Guid.NewGuid(),
            name.Value,
            name.Normalized,
            NormalizeDescription(description),
            isActive: true,
            createdAtUtc);
    }

    public void Update(TagName name, string? description)
    {
        Name = name.Value;
        NormalizedName = name.Normalized;
        Description = NormalizeDescription(description);
    }

    public void SetActive(bool isActive) => IsActive = isActive;

    private static string? NormalizeDescription(string? description)
    {
        return string.IsNullOrWhiteSpace(description) ? null : description.Trim();
    }
}
