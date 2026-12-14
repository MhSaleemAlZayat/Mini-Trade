using MiniTrade.Domain.Entities;

namespace MiniTrade.Application.Abstractions.Persistence;

public interface ISettingsRepository
{
    Task<AppSettings?> GetAsync(CancellationToken ct);
    Task AddAsync(AppSettings settings, CancellationToken ct);
}
