using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MiniTrade.Application.Abstractions.Backup;
using MiniTrade.Application.Abstractions.Diagnostics;
using MiniTrade.Application.Abstractions.Pdf;
using MiniTrade.Application.Abstractions.Persistence;
using MiniTrade.Application.Abstractions.Security;
using MiniTrade.Application.Abstractions.Time;
using MiniTrade.Infrastructure.Backup;
using MiniTrade.Infrastructure.Diagnostics;
using MiniTrade.Infrastructure.Pdf;
using MiniTrade.Infrastructure.Persistence;
using MiniTrade.Infrastructure.Persistence.Repositories;
using MiniTrade.Infrastructure.Security;
using MiniTrade.Infrastructure.Time;

namespace MiniTrade.Infrastructure;

public sealed record InfrastructureOptions(
    string DatabasePath,
    string LogsFolderPath,
    string? CustomFontsFolderPath = null);

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        InfrastructureOptions options)
    {
        services.AddSingleton(options);

        var connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = options.DatabasePath,
            Mode = SqliteOpenMode.ReadWriteCreate,
            Pooling = true
        }.ToString();

        services.AddDbContext<AppDbContext>(builder =>
            builder.UseSqlite(connectionString));

        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<ISettingsRepository, SettingsRepository>();
        services.AddScoped<IItemRepository, ItemRepository>();
        services.AddScoped<ICategoryRepository, CategoryRepository>();
        services.AddScoped<IItemTypeRepository, ItemTypeRepository>();
        services.AddScoped<IStoreRepository, StoreRepository>();
        services.AddScoped<IClientRepository, ClientRepository>();
        services.AddScoped<IPurchaseRepository, PurchaseRepository>();
        services.AddScoped<ILedgerRepository, LedgerRepository>();
        services.AddScoped<IProductionRepository, ProductionRepository>();
        services.AddScoped<ISalesRepository, SalesRepository>();
        services.AddScoped<IPaymentRepository, PaymentRepository>();
        services.AddScoped<IReportRepository, ReportRepository>();

        services.AddSingleton<IPasswordHasher, Pbkdf2PasswordHasher>();
        services.AddSingleton<IDateTimeProvider, SystemDateTimeProvider>();
        services.AddScoped<IAppHealthService, SqliteHealthService>();
        services.AddSingleton<IAppMetrics, AppMetrics>();
        services.AddSingleton<IDatabaseBackupService, SqliteBackupService>();
        services.AddSingleton<IInvoicePdfService, QuestPdfInvoiceService>();

        return services;
    }

    public static async Task InitializeDatabaseAsync(IServiceProvider serviceProvider, CancellationToken ct = default)
    {
        var options = serviceProvider.GetRequiredService<InfrastructureOptions>();
        var dbDirectory = Path.GetDirectoryName(options.DatabasePath);
        if (!string.IsNullOrWhiteSpace(dbDirectory))
        {
            Directory.CreateDirectory(dbDirectory);
        }

        await using var scope = serviceProvider.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await dbContext.Database.MigrateAsync(ct);
        await dbContext.Database.ExecuteSqlRawAsync("PRAGMA journal_mode=WAL; PRAGMA foreign_keys=ON;", ct);
    }
}
