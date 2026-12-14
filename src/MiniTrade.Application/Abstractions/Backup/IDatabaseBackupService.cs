using MiniTrade.Application.DTOs;
using MiniTrade.Domain.Common;

namespace MiniTrade.Application.Abstractions.Backup;

public interface IDatabaseBackupService
{
    Task<Result<BackupResultDto>> CreateBackupAsync(string destinationPath, CancellationToken ct);
    Task<Result<RestorePreviewDto>> ValidateBackupFileAsync(string sourcePath, CancellationToken ct);
    Task<Result> RestoreDatabaseAsync(string sourcePath, CancellationToken ct);
}
