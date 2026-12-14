using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using MiniTrade.Application;
using MiniTrade.Application.Abstractions.Diagnostics;
using MiniTrade.Application.Abstractions.Persistence;
using MiniTrade.Application.Abstractions.Security;
using MiniTrade.Application.Features.Auth;
using MiniTrade.Application.Features.Settings;
using MiniTrade.Domain.Entities;
using MiniTrade.Domain.Enums;
using MiniTrade.Domain.ValueObjects;

namespace MiniTrade.Infrastructure.Tests;

public sealed class SqliteFoundationTests : IDisposable
{
    private readonly string _tempDir;
    private readonly string _dbPath;
    private readonly string _logsDir;

    public SqliteFoundationTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "minitrade-infra-tests", Guid.NewGuid().ToString("N"));
        _dbPath = Path.Combine(_tempDir, "minitrade.db");
        _logsDir = Path.Combine(_tempDir, "logs");
        Directory.CreateDirectory(_tempDir);
    }

    [Fact]
    public async Task InitializeAndAuthFlow_PersistsAcrossScopesAndPassesHealthCheck()
    {
        await using var provider = BuildServiceProvider(new TestCurrentUser());
        await DependencyInjection.InitializeDatabaseAsync(provider);

        await using (var scope = provider.CreateAsyncScope())
        {
            var createAdmin = scope.ServiceProvider.GetRequiredService<CreateInitialAdminHandler>();
            var created = await createAdmin.HandleAsync(
                new CreateInitialAdminCommand("admin", "StrongPass1", "Vase Workshop", "USD", "$", AppLanguage.En),
                CancellationToken.None);

            Assert.True(created.IsSuccess);
        }

        await using (var scope = provider.CreateAsyncScope())
        {
            var login = scope.ServiceProvider.GetRequiredService<LoginHandler>();
            var badLogin = await login.HandleAsync(new LoginCommand("admin", "WrongPass1"), CancellationToken.None);
            Assert.True(badLogin.IsFailure);

            var goodLogin = await login.HandleAsync(new LoginCommand("admin", "StrongPass1"), CancellationToken.None);
            Assert.True(goodLogin.IsSuccess);
            Assert.Equal("admin", goodLogin.Value.Username);

            var health = scope.ServiceProvider.GetRequiredService<IAppHealthService>();
            var report = await health.CheckHealthAsync(CancellationToken.None);

            Assert.True(report.DatabaseConnected);
            Assert.True(report.IntegrityCheckPassed);
            Assert.NotEqual("None", report.SchemaVersion);
            Assert.True(report.DatabaseSizeBytes > 0);
        }
    }

    [Fact]
    public async Task UnitOfWork_Rollback_DiscardsUncommittedChanges()
    {
        await using var provider = BuildServiceProvider(new TestCurrentUser());
        await DependencyInjection.InitializeDatabaseAsync(provider);

        await using (var scope = provider.CreateAsyncScope())
        {
            var uow = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
            var users = scope.ServiceProvider.GetRequiredService<IUserRepository>();
            var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();

            var (hash, salt) = hasher.HashPassword("StrongPass1");
            var user = User.Create(Username.Create("tempuser").Value, hash, salt, UserRole.Admin, DateTimeOffset.UtcNow).Value;

            await using var tx = await uow.BeginTransactionAsync(CancellationToken.None);
            await users.AddAsync(user, CancellationToken.None);
            await uow.SaveChangesAsync(CancellationToken.None);
            await tx.RollbackAsync(CancellationToken.None);
        }

        await using (var verifyScope = provider.CreateAsyncScope())
        {
            var hasAny = verifyScope.ServiceProvider.GetRequiredService<HasAnyUsersHandler>();
            Assert.False(await hasAny.HandleAsync(new HasAnyUsersQuery(), CancellationToken.None));
        }
    }

    [Fact]
    public async Task UpdateAppSettings_PersistsArabicAndTaxSettings()
    {
        var session = new TestCurrentUser { IsAuthenticated = true, UserId = Guid.NewGuid(), Role = UserRole.Admin };
        await using var provider = BuildServiceProvider(session);
        await DependencyInjection.InitializeDatabaseAsync(provider);

        await using (var scope = provider.CreateAsyncScope())
        {
            var createAdmin = scope.ServiceProvider.GetRequiredService<CreateInitialAdminHandler>();
            await createAdmin.HandleAsync(
                new CreateInitialAdminCommand("admin", "StrongPass1", "Initial Shop", "USD", "$", AppLanguage.En),
                CancellationToken.None);

            var update = scope.ServiceProvider.GetRequiredService<UpdateAppSettingsHandler>();
            var res = await update.HandleAsync(
                new UpdateAppSettingsCommand("متجر التحف", "القاهرة", "0100", "EGP", "ج.م", true, 14m, AppLanguage.Ar, true, _tempDir),
                CancellationToken.None);

            Assert.True(res.IsSuccess);
        }

        await using (var verifyScope = provider.CreateAsyncScope())
        {
            var getSettings = verifyScope.ServiceProvider.GetRequiredService<GetAppSettingsHandler>();
            var loaded = await getSettings.HandleAsync(new GetAppSettingsQuery(), CancellationToken.None);

            Assert.True(loaded.IsSuccess);
            Assert.Equal("متجر التحف", loaded.Value.BusinessName);
            Assert.Equal(AppLanguage.Ar, loaded.Value.UiLanguage);
            Assert.True(loaded.Value.TaxEnabled);
            Assert.Equal(14m, loaded.Value.DefaultTaxRatePercent);
        }
    }

    private ServiceProvider BuildServiceProvider(ICurrentUserService currentUser)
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
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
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
