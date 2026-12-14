using FluentValidation;
using MiniTrade.Application.Features.Settings;

namespace MiniTrade.Application.Validators;

public sealed class ValidateBackupQueryValidator : AbstractValidator<ValidateBackupQuery>
{
    public ValidateBackupQueryValidator()
    {
        RuleFor(x => x.SourcePath)
            .NotEmpty()
            .WithErrorCode("Backup.SourceRequired");
    }
}

public sealed class RestoreDatabaseCommandValidator : AbstractValidator<RestoreDatabaseCommand>
{
    public RestoreDatabaseCommandValidator()
    {
        RuleFor(x => x.SourcePath)
            .NotEmpty()
            .WithErrorCode("Backup.SourceRequired");
    }
}
