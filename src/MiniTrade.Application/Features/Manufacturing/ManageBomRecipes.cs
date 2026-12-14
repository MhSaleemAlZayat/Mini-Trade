using FluentValidation;
using MiniTrade.Application.Abstractions.Persistence;
using MiniTrade.Application.Abstractions.Security;
using MiniTrade.Application.Abstractions.Time;
using MiniTrade.Application.Common;
using MiniTrade.Application.DTOs;
using MiniTrade.Application.Validators;
using MiniTrade.Domain.Common;
using MiniTrade.Domain.Entities;
using MiniTrade.Domain.ValueObjects;

namespace MiniTrade.Application.Features.Manufacturing;

public sealed record ListBomRecipesQuery(Guid? OutputItemId = null, bool IncludeInactive = false);

public sealed record CreateBomRecipeCommand(
    string Name,
    Guid OutputItemId,
    decimal DefaultOutputQuantity,
    decimal DefaultLaborCost,
    IReadOnlyList<BomLineInputDto> Lines);

public sealed record UpdateBomRecipeCommand(
    Guid Id,
    string Name,
    Guid OutputItemId,
    decimal DefaultOutputQuantity,
    decimal DefaultLaborCost,
    IReadOnlyList<BomLineInputDto> Lines);

public sealed record DeleteBomRecipeCommand(Guid Id);

public sealed class ListBomRecipesHandler(IProductionRepository production, ICurrentUserService currentUser)
{
    public async Task<Result<IReadOnlyList<BomRecipeDto>>> HandleAsync(ListBomRecipesQuery query, CancellationToken ct)
    {
        var auth = AuthGuard.EnsureAuthenticated(currentUser);
        if (auth.IsFailure) return auth.Error;

        return Result.Success(await production.ListRecipesAsync(query.OutputItemId, query.IncludeInactive, ct));
    }
}

public sealed class CreateBomRecipeHandler(
    IProductionRepository production,
    IItemRepository items,
    IUnitOfWork unitOfWork,
    ICurrentUserService currentUser,
    IDateTimeProvider clock,
    IValidator<CreateBomRecipeCommand> validator)
{
    public async Task<Result<Guid>> HandleAsync(CreateBomRecipeCommand command, CancellationToken ct)
    {
        var auth = AuthGuard.EnsureAuthenticated(currentUser);
        if (auth.IsFailure) return auth.Error;

        var validation = await validator.ValidateToResultAsync(command, ct);
        if (validation.IsFailure) return validation.Error;

        var outputItem = await items.GetByIdAsync(command.OutputItemId, ct);
        if (outputItem is null || !outputItem.IsActive || !outputItem.CanManufacture)
        {
            return Error.Validation("Assembly.OutputNotManufacturable", "Selected output item must be active and marked as manufacturable.");
        }

        var normalized = command.Name.Trim().ToUpperInvariant();
        if (await production.GetRecipeByNormalizedNameAsync(normalized, ct) is not null)
        {
            return Error.Conflict("Assembly.DuplicateRecipeName", "A recipe with this name already exists.");
        }

        foreach (var compId in command.Lines.Select(l => l.ComponentItemId).Distinct())
        {
            var comp = await items.GetByIdAsync(compId, ct);
            if (comp is null || !comp.IsActive)
            {
                return Error.NotFound("Inventory.ItemNotFound", "One or more component items were not found or are inactive.");
            }
        }

        var drafts = command.Lines.Select(l => new BomLineDraft(l.ComponentItemId, l.QuantityRequired)).ToList();
        var recipeResult = BomRecipe.Create(
            command.Name,
            command.OutputItemId,
            command.DefaultOutputQuantity,
            Money.FromDecimal(command.DefaultLaborCost),
            clock.UtcNow,
            drafts);

        if (recipeResult.IsFailure) return recipeResult.Error;

        await production.AddRecipeAsync(recipeResult.Value, ct);
        await unitOfWork.SaveChangesAsync(ct);
        return recipeResult.Value.Id;
    }
}

public sealed class UpdateBomRecipeHandler(
    IProductionRepository production,
    IItemRepository items,
    IUnitOfWork unitOfWork,
    ICurrentUserService currentUser,
    IValidator<UpdateBomRecipeCommand> validator)
{
    public async Task<Result> HandleAsync(UpdateBomRecipeCommand command, CancellationToken ct)
    {
        var auth = AuthGuard.EnsureAuthenticated(currentUser);
        if (auth.IsFailure) return auth;

        var validation = await validator.ValidateToResultAsync(command, ct);
        if (validation.IsFailure) return validation;

        var recipe = await production.GetRecipeByIdAsync(command.Id, ct);
        if (recipe is null) return Error.NotFound("Assembly.RecipeNotFound", "BOM recipe was not found.");

        var outputItem = await items.GetByIdAsync(command.OutputItemId, ct);
        if (outputItem is null || !outputItem.IsActive || !outputItem.CanManufacture)
        {
            return Error.Validation("Assembly.OutputNotManufacturable", "Selected output item must be active and marked as manufacturable.");
        }

        var normalized = command.Name.Trim().ToUpperInvariant();
        var conflict = await production.GetRecipeByNormalizedNameAsync(normalized, ct);
        if (conflict is not null && conflict.Id != recipe.Id)
        {
            return Error.Conflict("Assembly.DuplicateRecipeName", "A recipe with this name already exists.");
        }

        var drafts = command.Lines.Select(l => new BomLineDraft(l.ComponentItemId, l.QuantityRequired)).ToList();
        var update = recipe.Update(
            command.Name,
            command.OutputItemId,
            command.DefaultOutputQuantity,
            Money.FromDecimal(command.DefaultLaborCost),
            drafts);

        if (update.IsFailure) return update;

        await unitOfWork.SaveChangesAsync(ct);
        return Result.Success();
    }
}

public sealed class DeleteBomRecipeHandler(
    IProductionRepository production,
    IUnitOfWork unitOfWork,
    ICurrentUserService currentUser)
{
    public async Task<Result> HandleAsync(DeleteBomRecipeCommand command, CancellationToken ct)
    {
        var auth = AuthGuard.EnsureAuthenticated(currentUser);
        if (auth.IsFailure) return auth;

        var recipe = await production.GetRecipeByIdAsync(command.Id, ct);
        if (recipe is null) return Error.NotFound("Assembly.RecipeNotFound", "BOM recipe was not found.");

        production.RemoveRecipe(recipe);
        await unitOfWork.SaveChangesAsync(ct);
        return Result.Success();
    }
}
