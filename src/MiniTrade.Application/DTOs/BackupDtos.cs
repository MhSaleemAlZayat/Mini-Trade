namespace MiniTrade.Application.DTOs;

public sealed record BackupResultDto(
    string FilePath,
    long FileSizeBytes,
    DateTimeOffset CompletedAtUtc);

public sealed record RestorePreviewDto(
    string SourcePath,
    long FileSizeBytes,
    string LatestMigration,
    bool IsCompatible);
