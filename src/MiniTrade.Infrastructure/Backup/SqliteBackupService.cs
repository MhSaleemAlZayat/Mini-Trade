using System.Text;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using MiniTrade.Application.Abstractions.Backup;
using MiniTrade.Application.Abstractions.Time;
using MiniTrade.Application.DTOs;
using MiniTrade.Domain.Common;
using MiniTrade.Infrastructure.Persistence;

namespace MiniTrade.Infrastructure.Backup;

internal sealed class SqliteBackupService(
    InfrastructureOptions options,
    IServiceScopeFactory scopeFactory,
    IDateTimeProvider clock,
    ILogger<SqliteBackupService> logger) : IDatabaseBackupService
{
    private static readonly byte[] SqliteHeader = Encoding.ASCII.GetBytes("SQLite format 3\0");

    public async Task<Result<BackupResultDto>> CreateBackupAsync(string destinationPath, CancellationToken ct)
    {
        var fullDest = Path.GetFullPath(destinationPath);
        if (string.Equals(fullDest, Path.GetFullPath(options.DatabasePath), StringComparison.OrdinalIgnoreCase))
        {
            return Error.Validation("Backup.SameAsLiveDatabase", "Backup destination cannot overwrite the active database file.");
        }

        if (!File.Exists(options.DatabasePath))
        {
            return Error.NotFound("Backup.LiveDatabaseMissing", "Active database file was not found.");
        }

        try
        {
            var destDir = Path.GetDirectoryName(fullDest);
            if (!string.IsNullOrWhiteSpace(destDir))
            {
                Directory.CreateDirectory(destDir);
            }

            var tempPath = $"{fullDest}.{Guid.NewGuid():N}.tmp";
            try
            {
                await BackupFileAsync(options.DatabasePath, tempPath, ct);
                File.Move(tempPath, fullDest, overwrite: true);
            }
            catch
            {
                if (File.Exists(tempPath))
                {
                    File.Delete(tempPath);
                }
                throw;
            }

            var size = new FileInfo(fullDest).Length;
            return new BackupResultDto(fullDest, size, clock.UtcNow);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to create SQLite backup at {DestinationPath}", fullDest);
            return Error.Unexpected("Backup.CreateFailed", "Failed to create database backup.");
        }
    }

    public async Task<Result<RestorePreviewDto>> ValidateBackupFileAsync(string sourcePath, CancellationToken ct)
    {
        var fullSource = Path.GetFullPath(sourcePath);
        if (!File.Exists(fullSource))
        {
            return Error.NotFound("Backup.SourceNotFound", "The selected backup file does not exist.");
        }

        var fileInfo = new FileInfo(fullSource);
        if (fileInfo.Length < 100 || !HasValidSqliteHeader(fullSource))
        {
            return Error.Validation("Backup.InvalidFile", "The selected file is not a valid SQLite database.");
        }

        try
        {
            var connString = new SqliteConnectionStringBuilder
            {
                DataSource = fullSource,
                Mode = SqliteOpenMode.ReadOnly,
                Pooling = false
            }.ToString();

            await using var conn = new SqliteConnection(connString);
            await conn.OpenAsync(ct);

            await using (var tableCmd = conn.CreateCommand())
            {
                tableCmd.CommandText =
                    "SELECT COUNT(*) FROM sqlite_master WHERE type='table' AND name IN ('users', 'app_settings', '__EFMigrationsHistory');";
                var tableCount = Convert.ToInt32(await tableCmd.ExecuteScalarAsync(ct));
                if (tableCount < 3)
                {
                    return Error.Validation("Backup.InvalidSchema", "The backup file does not contain a valid Mini-Trade schema.");
                }
            }

            var appliedMigrations = new List<string>();
            await using (var migCmd = conn.CreateCommand())
            {
                migCmd.CommandText = "SELECT MigrationId FROM __EFMigrationsHistory ORDER BY MigrationId;";
                await using var reader = await migCmd.ExecuteReaderAsync(ct);
                while (await reader.ReadAsync(ct))
                {
                    appliedMigrations.Add(reader.GetString(0));
                }
            }

            await using var scope = scopeFactory.CreateAsyncScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var knownMigrations = dbContext.Database.GetMigrations().ToHashSet(StringComparer.Ordinal);
            var isCompatible = appliedMigrations.Count > 0 && appliedMigrations.All(knownMigrations.Contains);
            var latest = appliedMigrations.LastOrDefault() ?? "None";

            return new RestorePreviewDto(fullSource, fileInfo.Length, latest, isCompatible);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Backup validation failed for {SourcePath}", fullSource);
            return Error.Validation("Backup.InvalidFile", "The selected file could not be opened as a valid Mini-Trade backup.");
        }
    }

    public async Task<Result> RestoreDatabaseAsync(string sourcePath, CancellationToken ct)
    {
        var fullSource = Path.GetFullPath(sourcePath);
        var fullLive = Path.GetFullPath(options.DatabasePath);

        if (string.Equals(fullSource, fullLive, StringComparison.OrdinalIgnoreCase))
        {
            return Error.Validation("Backup.SameAsLiveDatabase", "Cannot restore directly from the active database file.");
        }

        var previewResult = await ValidateBackupFileAsync(fullSource, ct);
        if (previewResult.IsFailure)
        {
            return previewResult;
        }

        if (!previewResult.Value.IsCompatible)
        {
            return Error.Validation("Backup.IncompatibleSchema", "This backup was created by an incompatible newer version of Mini-Trade.");
        }

        try
        {
            if (File.Exists(fullLive))
            {
                var recoveryDir = Path.Combine(Path.GetDirectoryName(fullLive)!, "recovery");
                var safetyPath = Path.Combine(recoveryDir, $"pre-restore-{clock.UtcNow:yyyyMMdd-HHmmss}.db");
                var safetyResult = await CreateBackupAsync(safetyPath, ct);
                if (safetyResult.IsFailure)
                {
                    return safetyResult;
                }
            }

            SqliteConnection.ClearAllPools();

            var tempRestore = $"{fullLive}.{Guid.NewGuid():N}.restore.tmp";
            try
            {
                await BackupFileAsync(fullSource, tempRestore, ct);
                SqliteConnection.ClearAllPools();
                DeleteIfExists($"{fullLive}-wal");
                DeleteIfExists($"{fullLive}-shm");
                File.Move(tempRestore, fullLive, overwrite: true);
            }
            catch
            {
                if (File.Exists(tempRestore))
                {
                    File.Delete(tempRestore);
                }
                throw;
            }

            await using var scope = scopeFactory.CreateAsyncScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            await dbContext.Database.MigrateAsync(ct);
            await dbContext.Database.ExecuteSqlRawAsync("PRAGMA journal_mode=WAL; PRAGMA foreign_keys=ON;", ct);

            return Result.Success();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Database restore failed from {SourcePath}", fullSource);
            return Error.Unexpected("Backup.RestoreFailed", "Failed to restore database from backup.");
        }
    }

    private static async Task BackupFileAsync(string sourcePath, string destinationPath, CancellationToken ct)
    {
        var sourceCs = new SqliteConnectionStringBuilder
        {
            DataSource = sourcePath,
            Mode = SqliteOpenMode.ReadOnly,
            Pooling = false
        }.ToString();

        var destCs = new SqliteConnectionStringBuilder
        {
            DataSource = destinationPath,
            Mode = SqliteOpenMode.ReadWriteCreate,
            Pooling = false
        }.ToString();

        await using var source = new SqliteConnection(sourceCs);
        await using var destination = new SqliteConnection(destCs);
        await source.OpenAsync(ct);
        await destination.OpenAsync(ct);
        source.BackupDatabase(destination);
    }

    private static bool HasValidSqliteHeader(string path)
    {
        var buffer = new byte[SqliteHeader.Length];
        using var stream = File.OpenRead(path);
        var read = stream.Read(buffer, 0, buffer.Length);
        return read == SqliteHeader.Length && buffer.AsSpan().SequenceEqual(SqliteHeader);
    }

    private static void DeleteIfExists(string path)
    {
        if (File.Exists(path))
        {
            File.Delete(path);
        }
    }
}
