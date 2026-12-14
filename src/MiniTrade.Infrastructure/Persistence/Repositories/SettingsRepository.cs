using Microsoft.EntityFrameworkCore;
using MiniTrade.Application.Abstractions.Persistence;
using MiniTrade.Domain.Entities;

namespace MiniTrade.Infrastructure.Persistence.Repositories;

internal sealed class SettingsRepository(AppDbContext dbContext) : ISettingsRepository
{
    public Task<AppSettings?> GetAsync(CancellationToken ct)
    {
        return dbContext.AppSettings.FirstOrDefaultAsync(s => s.Id == AppSettings.SingletonId, ct);
    }

    public async Task AddAsync(AppSettings settings, CancellationToken ct)
    {
        await dbContext.AppSettings.AddAsync(settings, ct);
    }
}
