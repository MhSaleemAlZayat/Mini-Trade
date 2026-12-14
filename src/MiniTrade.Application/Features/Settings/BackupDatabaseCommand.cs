using Microsoft.Extensions.Logging;
using MiniTrade.Application.Abstractions.Backup;
using MiniTrade.Application.Abstractions.Diagnostics;
using MiniTrade.Application.Abstractions.Persistence;
using MiniTrade.Application.Abstractions.Security;
using MiniTrade.Application.Abstractions.Time;
using MiniTrade.Application.Common;
using MiniTrade.Application.DTOs;
using MiniTrade.Domain.Common;

namespace MiniTrade.Application.Features.Settings;

public sealed record BackupDatabaseCommand(string? DestinationPath);

public sealed class BackupDatabaseHandler(
    IDatabaseBackupService backupService,
    ISettingsRepository settingsRepository,
    IUnitOfWork unitOfWork,
    ICurrentUserService currentUser,
    IDateTimeProvider clock,
    IAppMetrics metrics,
    ILogger<BackupDatabaseHandler> logger)
{
    public async Task<Result<BackupResultDto>> HandleAsync(BackupDatabaseCommand command, CancellationToken ct)
    {
        var admin = AuthGuard.EnsureAdmin(currentUser);
        if (admin.IsFailure)
        {
            return admin.Error;
        }

        var settings = await settingsRepository.GetAsync(ct);
        var destination = ResolveDestinationPath(command.DestinationPath, settings?.BackupFolderPath, clock.UtcNow);
        if (string.IsNullOrWhiteSpace(destination))
        {
            metrics.RecordBackupOperation("backup", false);
            return Error.Validation("Backup.DestinationRequired", "Please specify a backup file path or configure a backup folder.");
        }

        var result = await backupService.CreateBackupAsync(destination, ct);
        if (result.IsFailure)
        {
            metrics.RecordBackupOperation("backup", false);
            return result.Error;
        }

        if (settings is not null)
        {
            settings.MarkBackupCompleted(result.Value.CompletedAtUtc);
            await unitOfWork.SaveChangesAsync(ct);
        }

        metrics.RecordBackupOperation("backup", true);
        logger.LogInformation(
            "Admin {AdminId} created backup ({SizeBytes} bytes)",
            currentUser.UserId,
            result.Value.FileSizeBytes);

        return result;
    }

    private static string? ResolveDestinationPath(string? explicitPath, string? configuredFolder, DateTimeOffset utcNow)
    {
        if (!string.IsNullOrWhiteSpace(explicitPath))
        {
            return explicitPath.Trim();
        }

        if (string.IsNullOrWhiteSpace(configuredFolder))
        {
            return null;
        }

        var fileName = $"minitrade-backup-{utcNow:yyyyMMdd-HHmmss}.db";
        return Path.Combine(configuredFolder.Trim(), fileName);
    }
}
