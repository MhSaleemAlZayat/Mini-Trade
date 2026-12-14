using FluentValidation;
using MiniTrade.Application.Features.Manufacturing;

namespace MiniTrade.Application.Validators;

public sealed class CreateBomRecipeCommandValidator : AbstractValidator<CreateBomRecipeCommand>
{
    public CreateBomRecipeCommandValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(120).WithErrorCode("Assembly.RecipeNameInvalid");
        RuleFor(x => x.OutputItemId).NotEmpty().WithErrorCode("Inventory.ItemNotFound");
        RuleFor(x => x.DefaultOutputQuantity).GreaterThan(0m).WithErrorCode("Assembly.InvalidOutput");
        RuleFor(x => x.DefaultLaborCost).GreaterThanOrEqualTo(0m).WithErrorCode("Assembly.InvalidOutput");
        RuleFor(x => x.Lines).NotEmpty().WithErrorCode("Assembly.ComponentsRequired");
    }
}

public sealed class UpdateBomRecipeCommandValidator : AbstractValidator<UpdateBomRecipeCommand>
{
    public UpdateBomRecipeCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.Name).NotEmpty().MaximumLength(120).WithErrorCode("Assembly.RecipeNameInvalid");
        RuleFor(x => x.OutputItemId).NotEmpty().WithErrorCode("Inventory.ItemNotFound");
        RuleFor(x => x.DefaultOutputQuantity).GreaterThan(0m).WithErrorCode("Assembly.InvalidOutput");
        RuleFor(x => x.DefaultLaborCost).GreaterThanOrEqualTo(0m).WithErrorCode("Assembly.InvalidOutput");
        RuleFor(x => x.Lines).NotEmpty().WithErrorCode("Assembly.ComponentsRequired");
    }
}

public sealed class ExecuteProductionOrderCommandValidator : AbstractValidator<ExecuteProductionOrderCommand>
{
    public ExecuteProductionOrderCommandValidator()
    {
        RuleFor(x => x.OutputItemId).NotEmpty().WithErrorCode("Inventory.ItemNotFound");
        RuleFor(x => x.OutputQuantity).GreaterThan(0m).WithErrorCode("Assembly.InvalidOutput");
        RuleFor(x => x.LaborOrOverheadCost).GreaterThanOrEqualTo(0m).WithErrorCode("Assembly.InvalidOutput");
        RuleFor(x => x.Components).NotEmpty().WithErrorCode("Assembly.ComponentsRequired");
    }
}
