using FluentValidation;
using Microsoft.Extensions.Logging;
using MiniTrade.Application.Abstractions.Backup;
using MiniTrade.Application.Abstractions.Diagnostics;
using MiniTrade.Application.Abstractions.Security;
using MiniTrade.Application.Common;
using MiniTrade.Application.Validators;
using MiniTrade.Domain.Common;

namespace MiniTrade.Application.Features.Settings;

public sealed record RestoreDatabaseCommand(string SourcePath);

public sealed class RestoreDatabaseHandler(
    IDatabaseBackupService backupService,
    ICurrentUserService currentUser,
    IAppMetrics metrics,
    IValidator<RestoreDatabaseCommand> validator,
    ILogger<RestoreDatabaseHandler> logger)
{
    public async Task<Result> HandleAsync(RestoreDatabaseCommand command, CancellationToken ct)
    {
        var admin = AuthGuard.EnsureAdmin(currentUser);
        if (admin.IsFailure)
        {
            return admin;
        }

        var validation = await validator.ValidateToResultAsync(command, ct);
        if (validation.IsFailure)
        {
            metrics.RecordBackupOperation("restore", false);
            return validation;
        }

        var result = await backupService.RestoreDatabaseAsync(command.SourcePath.Trim(), ct);
        metrics.RecordBackupOperation("restore", result.IsSuccess);

        if (result.IsSuccess)
        {
            logger.LogInformation("Admin {AdminId} restored database from backup", currentUser.UserId);
        }

        return result;
    }
}
