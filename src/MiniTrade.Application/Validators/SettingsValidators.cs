using FluentValidation;
using MiniTrade.Application.Features.Settings;

namespace MiniTrade.Application.Validators;

public sealed class UpdateAppSettingsCommandValidator : AbstractValidator<UpdateAppSettingsCommand>
{
    public UpdateAppSettingsCommandValidator()
    {
        RuleFor(x => x.BusinessName)
            .NotEmpty()
            .MaximumLength(120)
            .WithErrorCode("Settings.BusinessNameInvalid");

        RuleFor(x => x.CurrencyCode)
            .NotEmpty()
            .MaximumLength(10)
            .WithErrorCode("Settings.CurrencyCodeInvalid");

        RuleFor(x => x.CurrencySymbol)
            .NotEmpty()
            .MaximumLength(5)
            .WithErrorCode("Settings.CurrencySymbolInvalid");

        RuleFor(x => x.DefaultTaxRatePercent)
            .InclusiveBetween(0m, 100m)
            .WithErrorCode("Tax.RateRange");
    }
}
