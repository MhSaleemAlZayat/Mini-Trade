using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using MiniTrade.Application;
using MiniTrade.Application.Abstractions.Security;
using MiniTrade.Application.Features.Contacts;
using MiniTrade.Domain.Enums;

namespace MiniTrade.Infrastructure.Tests;

public sealed class SqliteContactTests : IDisposable
{
    private readonly string _tempDir;
    private readonly string _dbPath;

    public SqliteContactTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "minitrade-contact-tests", Guid.NewGuid().ToString("N"));
        _dbPath = Path.Combine(_tempDir, "minitrade.db");
        Directory.CreateDirectory(_tempDir);
    }

    [Fact]
    public async Task StoresAndClients_CrudSearchArchiveAndStatement_WorkEndToEndInSqlite()
    {
        var services = new ServiceCollection();
        services.AddLogging(b => b.SetMinimumLevel(LogLevel.Warning));
        services.AddSingleton<ICurrentUserService>(new TestUser());
        services.AddApplication();
        services.AddInfrastructure(new InfrastructureOptions(_dbPath, Path.Combine(_tempDir, "logs")));

        await using var provider = services.BuildServiceProvider();
        await DependencyInjection.InitializeDatabaseAsync(provider);

        Guid storeId;
        Guid clientId;

        await using (var scope = provider.CreateAsyncScope())
        {
            var createStore = scope.ServiceProvider.GetRequiredService<CreateStoreHandler>();
            var store = await createStore.HandleAsync(
                new CreateStoreCommand("متجر الإضاءة", "0100111222", "Cairo", "Lamps & batteries"),
                CancellationToken.None);
            Assert.True(store.IsSuccess);
            storeId = store.Value.Id;

            var createClient = scope.ServiceProvider.GetRequiredService<CreateClientHandler>();
            var client = await createClient.HandleAsync(
                new CreateClientCommand("Omar Decor", "0122333444", "Alexandria", "Wholesale buyer"),
                CancellationToken.None);
            Assert.True(client.IsSuccess);
            clientId = client.Value.Id;
        }

        await using (var scope = provider.CreateAsyncScope())
        {
            var stores = await scope.ServiceProvider.GetRequiredService<ListStoresHandler>()
                .HandleAsync(new ListStoresQuery(Search: "الإضاءة"), CancellationToken.None);
            Assert.True(stores.IsSuccess);
            Assert.Single(stores.Value);

            var statement = await scope.ServiceProvider.GetRequiredService<GetClientStatementHandler>()
                .HandleAsync(new GetClientStatementQuery(clientId), CancellationToken.None);
            Assert.True(statement.IsSuccess);
            Assert.Equal("Omar Decor", statement.Value.Contact.Name);

            var archive = await scope.ServiceProvider.GetRequiredService<ArchiveStoreHandler>()
                .HandleAsync(new ArchiveStoreCommand(storeId, false), CancellationToken.None);
            Assert.True(archive.IsSuccess);

            var activeOnly = await scope.ServiceProvider.GetRequiredService<ListStoresHandler>()
                .HandleAsync(new ListStoresQuery(IncludeInactive: false), CancellationToken.None);
            Assert.Empty(activeOnly.Value);
        }
    }

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        if (Directory.Exists(_tempDir))
        {
            Directory.Delete(_tempDir, recursive: true);
        }
    }

    private sealed class TestUser : ICurrentUserService
    {
        public Guid? UserId { get; } = Guid.NewGuid();
        public string? Username => "admin";
        public UserRole? Role => UserRole.Admin;
        public bool IsAuthenticated => true;
    }
}
