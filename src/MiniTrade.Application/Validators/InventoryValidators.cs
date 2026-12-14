using FluentValidation;
using MiniTrade.Application.Features.Items;
using MiniTrade.Domain.ValueObjects;

namespace MiniTrade.Application.Validators;

public sealed class CreateCategoryCommandValidator : AbstractValidator<CreateCategoryCommand>
{
    public CreateCategoryCommandValidator()
    {
        RuleFor(x => x.Name)
            .Must(n => TagName.Create(n).IsSuccess)
            .WithErrorCode("Catalog.NameInvalid");
    }
}

public sealed class UpdateCategoryCommandValidator : AbstractValidator<UpdateCategoryCommand>
{
    public UpdateCategoryCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.Name)
            .Must(n => TagName.Create(n).IsSuccess)
            .WithErrorCode("Catalog.NameInvalid");
    }
}

public sealed class CreateItemTypeCommandValidator : AbstractValidator<CreateItemTypeCommand>
{
    public CreateItemTypeCommandValidator()
    {
        RuleFor(x => x.Name)
            .Must(n => TagName.Create(n).IsSuccess)
            .WithErrorCode("Catalog.NameInvalid");
    }
}

public sealed class UpdateItemTypeCommandValidator : AbstractValidator<UpdateItemTypeCommand>
{
    public UpdateItemTypeCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.Name)
            .Must(n => TagName.Create(n).IsSuccess)
            .WithErrorCode("Catalog.NameInvalid");
    }
}

public sealed class CreateItemCommandValidator : AbstractValidator<CreateItemCommand>
{
    public CreateItemCommandValidator()
    {
        RuleFor(x => x.Sku).Must(s => Sku.Create(s).IsSuccess).WithErrorCode("Inventory.SkuInvalid");
        RuleFor(x => x.Name).NotEmpty().MaximumLength(120).WithErrorCode("Inventory.NameInvalid");
        RuleFor(x => x.Unit).NotEmpty().MaximumLength(20).WithErrorCode("Inventory.UnitInvalid");
        RuleFor(x => x).Must(x => x.CanPurchase || x.CanManufacture || x.CanSell)
            .WithErrorCode("Inventory.CapabilityRequired");
        RuleFor(x => x.InitialQuantity).GreaterThanOrEqualTo(0m).WithErrorCode("Inventory.NegativeValuesNotAllowed");
        RuleFor(x => x.InitialUnitCost).GreaterThanOrEqualTo(0m).WithErrorCode("Inventory.NegativeValuesNotAllowed");
        RuleFor(x => x.DefaultSalePrice).GreaterThanOrEqualTo(0m).WithErrorCode("Inventory.NegativeValuesNotAllowed");
        RuleFor(x => x.ReorderLevel).GreaterThanOrEqualTo(0m).WithErrorCode("Inventory.NegativeValuesNotAllowed");
    }
}

public sealed class UpdateItemCommandValidator : AbstractValidator<UpdateItemCommand>
{
    public UpdateItemCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.Sku).Must(s => Sku.Create(s).IsSuccess).WithErrorCode("Inventory.SkuInvalid");
        RuleFor(x => x.Name).NotEmpty().MaximumLength(120).WithErrorCode("Inventory.NameInvalid");
        RuleFor(x => x.Unit).NotEmpty().MaximumLength(20).WithErrorCode("Inventory.UnitInvalid");
        RuleFor(x => x).Must(x => x.CanPurchase || x.CanManufacture || x.CanSell)
            .WithErrorCode("Inventory.CapabilityRequired");
        RuleFor(x => x.DefaultSalePrice).GreaterThanOrEqualTo(0m).WithErrorCode("Inventory.NegativeValuesNotAllowed");
        RuleFor(x => x.ReorderLevel).GreaterThanOrEqualTo(0m).WithErrorCode("Inventory.NegativeValuesNotAllowed");
    }
}
