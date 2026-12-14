using Microsoft.Extensions.Logging.Abstractions;
using MiniTrade.Application.Abstractions.Backup;
using MiniTrade.Application.Abstractions.Diagnostics;
using MiniTrade.Application.Abstractions.Persistence;
using MiniTrade.Application.Abstractions.Security;
using MiniTrade.Application.Abstractions.Time;
using MiniTrade.Application.DTOs;
using MiniTrade.Application.Features.Settings;
using MiniTrade.Application.Validators;
using MiniTrade.Domain.Common;
using MiniTrade.Domain.Entities;
using MiniTrade.Domain.Enums;
using MiniTrade.Domain.ValueObjects;
using NSubstitute;

namespace MiniTrade.Application.Tests;

public sealed class BackupHandlerTests
{
    private readonly IDatabaseBackupService _backupService = Substitute.For<IDatabaseBackupService>();
    private readonly ISettingsRepository _settingsRepo = Substitute.For<ISettingsRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly ICurrentUserService _currentUser = Substitute.For<ICurrentUserService>();
    private readonly IDateTimeProvider _clock = Substitute.For<IDateTimeProvider>();
    private readonly IAppMetrics _metrics = Substitute.For<IAppMetrics>();

    [Fact]
    public async Task BackupDatabase_WhenNonAdmin_ReturnsForbidden()
    {
        _currentUser.IsAuthenticated.Returns(true);
        _currentUser.UserId.Returns(Guid.NewGuid());
        _currentUser.Role.Returns(UserRole.Staff);

        var handler = new BackupDatabaseHandler(
            _backupService,
            _settingsRepo,
            _unitOfWork,
            _currentUser,
            _clock,
            _metrics,
            NullLogger<BackupDatabaseHandler>.Instance);

        var result = await handler.HandleAsync(new BackupDatabaseCommand(@"C:\tmp\b.db"), CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal("Auth.AdminRequired", result.Error.Code);
    }

    [Fact]
    public async Task BackupDatabase_AsAdminWithFolderSetting_CreatesBackupAndUpdatesLastBackupTimestamp()
    {
        var now = new DateTimeOffset(2026, 12, 14, 4, 15, 0, TimeSpan.Zero);
        _clock.UtcNow.Returns(now);
        _currentUser.IsAuthenticated.Returns(true);
        _currentUser.UserId.Returns(Guid.NewGuid());
        _currentUser.Role.Returns(UserRole.Admin);

        var settings = AppSettings.Create(
            "Shop", null, null, "USD", "$", false, TaxRate.Zero, AppLanguage.En, true, @"C:\Backups").Value;
        _settingsRepo.GetAsync(Arg.Any<CancellationToken>()).Returns(settings);

        var expectedPath = Path.Combine(@"C:\Backups", "minitrade-backup-20261214-041500.db");
        _backupService.CreateBackupAsync(expectedPath, Arg.Any<CancellationToken>())
            .Returns(new BackupResultDto(expectedPath, 8192, now));

        var handler = new BackupDatabaseHandler(
            _backupService,
            _settingsRepo,
            _unitOfWork,
            _currentUser,
            _clock,
            _metrics,
            NullLogger<BackupDatabaseHandler>.Instance);

        var result = await handler.HandleAsync(new BackupDatabaseCommand(null), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(now, settings.LastBackupAtUtc);
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
        _metrics.Received(1).RecordBackupOperation("backup", true);
    }

    [Fact]
    public async Task RestoreDatabase_AsAdmin_DelegatesAndRecordsMetric()
    {
        _currentUser.IsAuthenticated.Returns(true);
        _currentUser.UserId.Returns(Guid.NewGuid());
        _currentUser.Role.Returns(UserRole.Admin);
        _backupService.RestoreDatabaseAsync(@"C:\Backups\valid.db", Arg.Any<CancellationToken>())
            .Returns(Result.Success());

        var handler = new RestoreDatabaseHandler(
            _backupService,
            _currentUser,
            _metrics,
            new RestoreDatabaseCommandValidator(),
            NullLogger<RestoreDatabaseHandler>.Instance);

        var result = await handler.HandleAsync(new RestoreDatabaseCommand(@"C:\Backups\valid.db"), CancellationToken.None);

        Assert.True(result.IsSuccess);
        _metrics.Received(1).RecordBackupOperation("restore", true);
    }
}
