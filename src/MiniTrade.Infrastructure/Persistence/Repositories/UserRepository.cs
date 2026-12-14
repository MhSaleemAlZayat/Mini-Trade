using Microsoft.EntityFrameworkCore;
using MiniTrade.Application.Abstractions.Persistence;
using MiniTrade.Domain.Entities;
using MiniTrade.Domain.Enums;

namespace MiniTrade.Infrastructure.Persistence.Repositories;

internal sealed class UserRepository(AppDbContext dbContext) : IUserRepository
{
    public Task<bool> AnyUsersExistAsync(CancellationToken ct)
    {
        return dbContext.Users.AnyAsync(ct);
    }

    public Task<User?> GetByIdAsync(Guid id, CancellationToken ct)
    {
        return dbContext.Users.FirstOrDefaultAsync(u => u.Id == id, ct);
    }

    public Task<User?> GetByNormalizedUsernameAsync(string normalizedUsername, CancellationToken ct)
    {
        return dbContext.Users.FirstOrDefaultAsync(u => u.NormalizedUsername == normalizedUsername, ct);
    }

    public async Task<IReadOnlyList<User>> ListAsync(CancellationToken ct)
    {
        return await dbContext.Users
            .AsNoTracking()
            .OrderBy(u => u.Username)
            .ToListAsync(ct);
    }

    public Task<int> CountActiveAdminsAsync(CancellationToken ct)
    {
        return dbContext.Users.CountAsync(u => u.Role == UserRole.Admin && u.IsActive, ct);
    }

    public async Task AddAsync(User user, CancellationToken ct)
    {
        await dbContext.Users.AddAsync(user, ct);
    }
}
