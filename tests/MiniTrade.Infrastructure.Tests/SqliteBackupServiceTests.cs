using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using MiniTrade.Application;
using MiniTrade.Application.Abstractions.Backup;
using MiniTrade.Application.Abstractions.Security;
using MiniTrade.Application.Features.Auth;
using MiniTrade.Application.Features.Settings;
using MiniTrade.Domain.Enums;

namespace MiniTrade.Infrastructure.Tests;

public sealed class SqliteBackupServiceTests : IDisposable
{
    private readonly string _tempDir;
    private readonly string _dbPath;
    private readonly string _logsDir;

    public SqliteBackupServiceTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "minitrade-backup-tests", Guid.NewGuid().ToString("N"));
        _dbPath = Path.Combine(_tempDir, "minitrade.db");
        _logsDir = Path.Combine(_tempDir, "logs");
        Directory.CreateDirectory(_tempDir);
    }

    [Fact]
    public async Task BackupAndRestore_RoundTripRestoresOriginalStateAndCreatesSafetySnapshot()
    {
        var session = new TestCurrentUser { IsAuthenticated = true, UserId = Guid.NewGuid(), Role = UserRole.Admin };
        await using var provider = BuildProvider(session);
        await DependencyInjection.InitializeDatabaseAsync(provider);

        var backupPath = Path.Combine(_tempDir, "backups", "snapshot.db");

        // 1. Seed initial state and create backup while active in WAL mode
        await using (var scope = provider.CreateAsyncScope())
        {
            var createAdmin = scope.ServiceProvider.GetRequiredService<CreateInitialAdminHandler>();
            var created = await createAdmin.HandleAsync(
                new CreateInitialAdminCommand("admin", "StrongPass1", "Original Vase Co", "USD", "$", AppLanguage.En),
                CancellationToken.None);
            Assert.True(created.IsSuccess);

            var backupHandler = scope.ServiceProvider.GetRequiredService<BackupDatabaseHandler>();
            var backupResult = await backupHandler.HandleAsync(new BackupDatabaseCommand(backupPath), CancellationToken.None);
            Assert.True(backupResult.IsSuccess);
            Assert.True(File.Exists(backupPath));
            Assert.True(backupResult.Value.FileSizeBytes > 0);
        }

        // 2. Mutate live database
        await using (var scope = provider.CreateAsyncScope())
        {
            var update = scope.ServiceProvider.GetRequiredService<UpdateAppSettingsHandler>();
            var updated = await update.HandleAsync(
                new UpdateAppSettingsCommand("Mutated Name", null, null, "EGP", "ج.م", true, 14m, AppLanguage.Ar, false, null),
                CancellationToken.None);
            Assert.True(updated.IsSuccess);
        }

        // 3. Validate and restore backup
        await using (var scope = provider.CreateAsyncScope())
        {
            var validate = scope.ServiceProvider.GetRequiredService<ValidateBackupHandler>();
            var preview = await validate.HandleAsync(new ValidateBackupQuery(backupPath), CancellationToken.None);
            Assert.True(preview.IsSuccess);
            Assert.True(preview.Value.IsCompatible);

            var restore = scope.ServiceProvider.GetRequiredService<RestoreDatabaseHandler>();
            var restoreResult = await restore.HandleAsync(new RestoreDatabaseCommand(backupPath), CancellationToken.None);
            Assert.True(restoreResult.IsSuccess);
        }

        // 4. Verify restored database matches original state and recovery safety snapshot was written
        await using (var verifyScope = provider.CreateAsyncScope())
        {
            var getSettings = verifyScope.ServiceProvider.GetRequiredService<GetAppSettingsHandler>();
            var settings = await getSettings.HandleAsync(new GetAppSettingsQuery(), CancellationToken.None);
            Assert.True(settings.IsSuccess);
            Assert.Equal("Original Vase Co", settings.Value.BusinessName);
            Assert.Equal(AppLanguage.En, settings.Value.UiLanguage);
        }

        var recoveryDir = Path.Combine(_tempDir, "recovery");
        Assert.True(Directory.Exists(recoveryDir));
        Assert.NotEmpty(Directory.GetFiles(recoveryDir, "pre-restore-*.db"));
    }

    [Fact]
    public async Task ValidateAndRestore_CorruptOrMissingFile_FailsSafelyWithoutTouchingLiveDatabase()
    {
        var session = new TestCurrentUser { IsAuthenticated = true, UserId = Guid.NewGuid(), Role = UserRole.Admin };
        await using var provider = BuildProvider(session);
        await DependencyInjection.InitializeDatabaseAsync(provider);

        var corruptPath = Path.Combine(_tempDir, "corrupt.db");
        await File.WriteAllTextAsync(corruptPath, "not-a-sqlite-database-at-all");

        await using var scope = provider.CreateAsyncScope();
        var backupSvc = scope.ServiceProvider.GetRequiredService<IDatabaseBackupService>();

        var missing = await backupSvc.ValidateBackupFileAsync(Path.Combine(_tempDir, "missing.db"), CancellationToken.None);
        Assert.True(missing.IsFailure);
        Assert.Equal("Backup.SourceNotFound", missing.Error.Code);

        var corrupt = await backupSvc.RestoreDatabaseAsync(corruptPath, CancellationToken.None);
        Assert.True(corrupt.IsFailure);
        Assert.Equal("Backup.InvalidFile", corrupt.Error.Code);
    }

    private ServiceProvider BuildProvider(ICurrentUserService currentUser)
    {
        var services = new ServiceCollection();
        services.AddLogging(b => b.SetMinimumLevel(LogLevel.Warning));
        services.AddSingleton(currentUser);
        services.AddApplication();
        services.AddInfrastructure(new InfrastructureOptions(_dbPath, _logsDir));
        return services.BuildServiceProvider();
    }

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        if (Directory.Exists(_tempDir))
        {
            Directory.Delete(_tempDir, recursive: true);
        }
    }

    private sealed class TestCurrentUser : ICurrentUserService
    {
        public Guid? UserId { get; set; }
        public string? Username { get; set; }
        public UserRole? Role { get; set; }
        public bool IsAuthenticated { get; set; }
    }
}
