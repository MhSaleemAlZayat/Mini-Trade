using System.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using MiniTrade.Application.Abstractions.Diagnostics;
using MiniTrade.Application.Abstractions.Persistence;
using MiniTrade.Application.DTOs;
using MiniTrade.Infrastructure.Persistence;

namespace MiniTrade.Infrastructure.Diagnostics;

internal sealed class SqliteHealthService(
    AppDbContext dbContext,
    ISettingsRepository settingsRepository,
    InfrastructureOptions options,
    ILogger<SqliteHealthService> logger) : IAppHealthService
{
    private static readonly string[] ArabicCandidateFonts = ["segoeui.ttf", "tahoma.ttf", "arial.ttf"];

    public async Task<SystemHealthDto> CheckHealthAsync(CancellationToken ct)
    {
        var dbConnected = false;
        var integrityOk = false;
        var schemaVersion = "None";

        try
        {
            dbConnected = await dbContext.Database.CanConnectAsync(ct);
            if (dbConnected)
            {
                integrityOk = await CheckIntegrityAsync(ct);
                var applied = await dbContext.Database.GetAppliedMigrationsAsync(ct);
                schemaVersion = applied.LastOrDefault() ?? "None";
            }
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Health check failed while inspecting SQLite database");
        }

        var dbSize = File.Exists(options.DatabasePath) ? new FileInfo(options.DatabasePath).Length : 0L;
        var settings = dbConnected ? await settingsRepository.GetAsync(ct) : null;

        var backupTarget = !string.IsNullOrWhiteSpace(settings?.BackupFolderPath)
            ? settings.BackupFolderPath
            : Path.GetDirectoryName(options.DatabasePath);

        var backupWritable = CheckFolderWritable(backupTarget);
        var arabicFontAvailable = CheckArabicFontAvailable();
        var isHealthy = dbConnected && integrityOk && backupWritable && arabicFontAvailable;

        return new SystemHealthDto(
            isHealthy,
            dbConnected,
            integrityOk,
            schemaVersion,
            dbSize,
            backupWritable,
            arabicFontAvailable,
            settings?.LastBackupAtUtc,
            options.LogsFolderPath);
    }

    private async Task<bool> CheckIntegrityAsync(CancellationToken ct)
    {
        var connection = dbContext.Database.GetDbConnection();
        var shouldClose = connection.State != ConnectionState.Open;
        if (shouldClose)
        {
            await connection.OpenAsync(ct);
        }

        try
        {
            await using var cmd = connection.CreateCommand();
            cmd.CommandText = "PRAGMA integrity_check;";
            var result = await cmd.ExecuteScalarAsync(ct);
            return string.Equals(result?.ToString(), "ok", StringComparison.OrdinalIgnoreCase);
        }
        finally
        {
            if (shouldClose)
            {
                await connection.CloseAsync();
            }
        }
    }

    private static bool CheckFolderWritable(string? folderPath)
    {
        if (string.IsNullOrWhiteSpace(folderPath))
        {
            return false;
        }

        try
        {
            Directory.CreateDirectory(folderPath);
            var probe = Path.Combine(folderPath, $".write-test-{Guid.NewGuid():N}.tmp");
            File.WriteAllText(probe, "ok");
            File.Delete(probe);
            return true;
        }
        catch
        {
            return false;
        }
    }

    private bool CheckArabicFontAvailable()
    {
        var systemFonts = Environment.GetFolderPath(Environment.SpecialFolder.Fonts);
        if (!string.IsNullOrWhiteSpace(systemFonts) &&
            ArabicCandidateFonts.Any(f => File.Exists(Path.Combine(systemFonts, f))))
        {
            return true;
        }

        return !string.IsNullOrWhiteSpace(options.CustomFontsFolderPath)
            && Directory.Exists(options.CustomFontsFolderPath)
            && Directory.EnumerateFiles(options.CustomFontsFolderPath, "*.ttf").Any();
    }
}
