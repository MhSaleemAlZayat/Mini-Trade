using FluentValidation;
using MiniTrade.Application.Features.Auth;
using MiniTrade.Domain.ValueObjects;

namespace MiniTrade.Application.Validators;

public sealed class CreateInitialAdminCommandValidator : AbstractValidator<CreateInitialAdminCommand>
{
    public CreateInitialAdminCommandValidator()
    {
        RuleFor(x => x.Username)
            .Must(u => Username.Create(u).IsSuccess)
            .WithErrorCode("Auth.UsernameInvalid")
            .WithMessage("Username must be 3-32 characters using letters, digits, '.', '-', or '_'.");

        RuleFor(x => x.Password)
            .NotEmpty()
            .MinimumLength(8)
            .WithErrorCode("Auth.PasswordTooShort")
            .WithMessage("Password must be at least 8 characters.");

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
    }
}

public sealed class LoginCommandValidator : AbstractValidator<LoginCommand>
{
    public LoginCommandValidator()
    {
        RuleFor(x => x.Username)
            .NotEmpty()
            .WithErrorCode("Auth.UsernameRequired");

        RuleFor(x => x.Password)
            .NotEmpty()
            .WithErrorCode("Auth.PasswordRequired");
    }
}

public sealed class ChangePasswordCommandValidator : AbstractValidator<ChangePasswordCommand>
{
    public ChangePasswordCommandValidator()
    {
        RuleFor(x => x.CurrentPassword)
            .NotEmpty()
            .WithErrorCode("Auth.CurrentPasswordRequired");

        RuleFor(x => x.NewPassword)
            .NotEmpty()
            .MinimumLength(8)
            .WithErrorCode("Auth.PasswordTooShort")
            .WithMessage("New password must be at least 8 characters.");
    }
}

public sealed class CreateUserCommandValidator : AbstractValidator<CreateUserCommand>
{
    public CreateUserCommandValidator()
    {
        RuleFor(x => x.Username)
            .Must(u => Username.Create(u).IsSuccess)
            .WithErrorCode("Auth.UsernameInvalid");

        RuleFor(x => x.Password)
            .NotEmpty()
            .MinimumLength(8)
            .WithErrorCode("Auth.PasswordTooShort");
    }
}
