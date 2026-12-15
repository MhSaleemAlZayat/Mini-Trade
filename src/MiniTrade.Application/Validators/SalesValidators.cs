using FluentValidation;
using MiniTrade.Application.Features.Sales;
using MiniTrade.Domain.Enums;

namespace MiniTrade.Application.Validators;

public sealed class CreateSalesInvoiceCommandValidator : AbstractValidator<CreateSalesInvoiceCommand>
{
    public CreateSalesInvoiceCommandValidator()
    {
        RuleFor(x => x.ClientId).NotEmpty().WithErrorCode("Contacts.ClientNotFound");
        RuleFor(x => x.PaidAmount).GreaterThanOrEqualTo(0m).WithErrorCode("Sales.PaidAmountInvalid");
        RuleFor(x => x.TaxRatePercent).InclusiveBetween(0m, 100m).WithErrorCode("Tax.RateRange");
        RuleFor(x => x.TaxRatePercent)
            .Equal(0m)
            .When(x => x.TaxMode == TaxMode.None)
            .WithErrorCode("Tax.RateMustBeZeroWhenNone");
        RuleFor(x => x.Lines).NotEmpty().WithErrorCode("Sales.LinesRequired");
        RuleForEach(x => x.Lines).ChildRules(line =>
        {
            line.RuleFor(l => l.ItemId).NotEmpty().WithErrorCode("Inventory.ItemNotFound");
            line.RuleFor(l => l.Quantity).GreaterThan(0m).WithErrorCode("Sales.InvalidLine");
            line.RuleFor(l => l.UnitPrice).GreaterThanOrEqualTo(0m).WithErrorCode("Sales.InvalidLine");
        });
    }
}
