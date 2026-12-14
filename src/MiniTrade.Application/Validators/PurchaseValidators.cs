using FluentValidation;
using MiniTrade.Application.Features.Purchases;
using MiniTrade.Domain.Enums;

namespace MiniTrade.Application.Validators;

public sealed class CreatePurchaseInvoiceCommandValidator : AbstractValidator<CreatePurchaseInvoiceCommand>
{
    public CreatePurchaseInvoiceCommandValidator()
    {
        RuleFor(x => x.StoreId).NotEmpty().WithErrorCode("Contacts.StoreNotFound");
        RuleFor(x => x.PaidAmount).GreaterThanOrEqualTo(0m).WithErrorCode("Purchase.PaidAmountInvalid");
        RuleFor(x => x.TaxRatePercent).InclusiveBetween(0m, 100m).WithErrorCode("Tax.RateRange");
        RuleFor(x => x.TaxRatePercent)
            .Equal(0m)
            .When(x => x.TaxMode == TaxMode.None)
            .WithErrorCode("Tax.RateMustBeZeroWhenNone");
        RuleFor(x => x.Lines).NotEmpty().WithErrorCode("Purchase.LinesRequired");
        RuleForEach(x => x.Lines).ChildRules(line =>
        {
            line.RuleFor(l => l.ItemId).NotEmpty().WithErrorCode("Inventory.ItemNotFound");
            line.RuleFor(l => l.Quantity).GreaterThan(0m).WithErrorCode("Purchase.InvalidLine");
            line.RuleFor(l => l.UnitPrice).GreaterThanOrEqualTo(0m).WithErrorCode("Purchase.InvalidLine");
        });
    }
}
