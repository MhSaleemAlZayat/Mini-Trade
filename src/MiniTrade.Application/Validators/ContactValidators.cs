using FluentValidation;
using MiniTrade.Application.Features.Contacts;

namespace MiniTrade.Application.Validators;

public sealed class CreateStoreCommandValidator : AbstractValidator<CreateStoreCommand>
{
    public CreateStoreCommandValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(120).WithErrorCode("Contacts.NameInvalid");
        RuleFor(x => x.Phone).MaximumLength(40).When(x => x.Phone is not null).WithErrorCode("Contacts.PhoneInvalid");
        RuleFor(x => x.Address).MaximumLength(250).When(x => x.Address is not null).WithErrorCode("Contacts.AddressInvalid");
        RuleFor(x => x.Notes).MaximumLength(500).When(x => x.Notes is not null).WithErrorCode("Contacts.NotesInvalid");
    }
}

public sealed class UpdateStoreCommandValidator : AbstractValidator<UpdateStoreCommand>
{
    public UpdateStoreCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.Name).NotEmpty().MaximumLength(120).WithErrorCode("Contacts.NameInvalid");
        RuleFor(x => x.Phone).MaximumLength(40).When(x => x.Phone is not null).WithErrorCode("Contacts.PhoneInvalid");
        RuleFor(x => x.Address).MaximumLength(250).When(x => x.Address is not null).WithErrorCode("Contacts.AddressInvalid");
        RuleFor(x => x.Notes).MaximumLength(500).When(x => x.Notes is not null).WithErrorCode("Contacts.NotesInvalid");
    }
}

public sealed class CreateClientCommandValidator : AbstractValidator<CreateClientCommand>
{
    public CreateClientCommandValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(120).WithErrorCode("Contacts.NameInvalid");
        RuleFor(x => x.Phone).MaximumLength(40).When(x => x.Phone is not null).WithErrorCode("Contacts.PhoneInvalid");
        RuleFor(x => x.Address).MaximumLength(250).When(x => x.Address is not null).WithErrorCode("Contacts.AddressInvalid");
        RuleFor(x => x.Notes).MaximumLength(500).When(x => x.Notes is not null).WithErrorCode("Contacts.NotesInvalid");
    }
}

public sealed class UpdateClientCommandValidator : AbstractValidator<UpdateClientCommand>
{
    public UpdateClientCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.Name).NotEmpty().MaximumLength(120).WithErrorCode("Contacts.NameInvalid");
        RuleFor(x => x.Phone).MaximumLength(40).When(x => x.Phone is not null).WithErrorCode("Contacts.PhoneInvalid");
        RuleFor(x => x.Address).MaximumLength(250).When(x => x.Address is not null).WithErrorCode("Contacts.AddressInvalid");
        RuleFor(x => x.Notes).MaximumLength(500).When(x => x.Notes is not null).WithErrorCode("Contacts.NotesInvalid");
    }
}
