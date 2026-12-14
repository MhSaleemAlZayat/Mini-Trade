using FluentValidation;
using MiniTrade.Application.Abstractions.Backup;
using MiniTrade.Application.Abstractions.Security;
using MiniTrade.Application.Common;
using MiniTrade.Application.DTOs;
using MiniTrade.Application.Validators;
using MiniTrade.Domain.Common;

namespace MiniTrade.Application.Features.Settings;

public sealed record ValidateBackupQuery(string SourcePath);

public sealed class ValidateBackupHandler(
    IDatabaseBackupService backupService,
    ICurrentUserService currentUser,
    IValidator<ValidateBackupQuery> validator)
{
    public async Task<Result<RestorePreviewDto>> HandleAsync(ValidateBackupQuery query, CancellationToken ct)
    {
        var admin = AuthGuard.EnsureAdmin(currentUser);
        if (admin.IsFailure)
        {
            return admin.Error;
        }

        var validation = await validator.ValidateToResultAsync(query, ct);
        if (validation.IsFailure)
        {
            return validation.Error;
        }

        return await backupService.ValidateBackupFileAsync(query.SourcePath.Trim(), ct);
    }
}
