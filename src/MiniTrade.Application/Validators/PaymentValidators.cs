using FluentValidation;
using MiniTrade.Application.Features.Payments;

namespace MiniTrade.Application.Validators;

public sealed class PayStoreCommandValidator : AbstractValidator<PayStoreCommand>
{
    public PayStoreCommandValidator()
    {
        RuleFor(x => x.StoreId).NotEmpty().WithErrorCode("Contacts.StoreNotFound");
        RuleFor(x => x.Amount).GreaterThan(0m).WithErrorCode("Payment.AmountInvalid");
        RuleFor(x => x.Reference).MaximumLength(80).WithErrorCode("Payment.ReferenceInvalid");
        RuleFor(x => x.Notes).MaximumLength(500).WithErrorCode("Payment.NotesInvalid");
    }
}

public sealed class ReceiveClientPaymentCommandValidator : AbstractValidator<ReceiveClientPaymentCommand>
{
    public ReceiveClientPaymentCommandValidator()
    {
        RuleFor(x => x.ClientId).NotEmpty().WithErrorCode("Contacts.ClientNotFound");
        RuleFor(x => x.Amount).GreaterThan(0m).WithErrorCode("Payment.AmountInvalid");
        RuleFor(x => x.Reference).MaximumLength(80).WithErrorCode("Payment.ReferenceInvalid");
        RuleFor(x => x.Notes).MaximumLength(500).WithErrorCode("Payment.NotesInvalid");
    }
}
