using MiniTrade.Application.Abstractions.Persistence;
using MiniTrade.Application.Abstractions.Time;
using MiniTrade.Application.Common;
using MiniTrade.Application.DTOs;
using MiniTrade.Domain.Common;
using MiniTrade.Domain.Entities;
using MiniTrade.Domain.ValueObjects;

namespace MiniTrade.Application.Features.Items;

internal static class TagAssignmentResolver
{
    public static async Task<Result<TagResolutionResult>> ResolveTagsAsync(
        IReadOnlyCollection<Guid>? existingCategoryIds,
        IReadOnlyCollection<string>? newCategoryNames,
        IReadOnlyCollection<Guid>? existingTypeIds,
        IReadOnlyCollection<string>? newTypeNames,
        ICategoryRepository categories,
        IItemTypeRepository itemTypes,
        IDateTimeProvider clock,
        CancellationToken ct)
    {
        var categoryLookup = new Dictionary<Guid, CatalogTagDto>();
        if (existingCategoryIds is { Count: > 0 })
        {
            var found = await categories.GetByIdsAsync(existingCategoryIds, ct);
            foreach (var cat in found)
            {
                categoryLookup[cat.Id] = cat.ToDto();
            }
        }

        if (newCategoryNames is { Count: > 0 })
        {
            foreach (var raw in newCategoryNames.Where(n => !string.IsNullOrWhiteSpace(n)))
            {
                var nameResult = TagName.Create(raw);
                if (nameResult.IsFailure)
                {
                    return nameResult.Error;
                }

                var existing = await categories.GetByNormalizedNameAsync(nameResult.Value.Normalized, ct);
                if (existing is null)
                {
                    existing = Category.Create(nameResult.Value, null, clock.UtcNow);
                    await categories.AddAsync(existing, ct);
                }
                else if (!existing.IsActive)
                {
                    existing.SetActive(true);
                }

                categoryLookup[existing.Id] = existing.ToDto();
            }
        }

        var typeLookup = new Dictionary<Guid, CatalogTagDto>();
        if (existingTypeIds is { Count: > 0 })
        {
            var found = await itemTypes.GetByIdsAsync(existingTypeIds, ct);
            foreach (var itemType in found)
            {
                typeLookup[itemType.Id] = itemType.ToDto();
            }
        }

        if (newTypeNames is { Count: > 0 })
        {
            foreach (var raw in newTypeNames.Where(n => !string.IsNullOrWhiteSpace(n)))
            {
                var nameResult = TagName.Create(raw);
                if (nameResult.IsFailure)
                {
                    return nameResult.Error;
                }

                var existing = await itemTypes.GetByNormalizedNameAsync(nameResult.Value.Normalized, ct);
                if (existing is null)
                {
                    existing = ItemType.Create(nameResult.Value, null, clock.UtcNow);
                    await itemTypes.AddAsync(existing, ct);
                }
                else if (!existing.IsActive)
                {
                    existing.SetActive(true);
                }

                typeLookup[existing.Id] = existing.ToDto();
            }
        }

        return new TagResolutionResult(categoryLookup, typeLookup);
    }

    internal sealed record TagResolutionResult(
        Dictionary<Guid, CatalogTagDto> CategoryLookup,
        Dictionary<Guid, CatalogTagDto> TypeLookup);
}
