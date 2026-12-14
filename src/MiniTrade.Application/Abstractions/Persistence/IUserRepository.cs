using MiniTrade.Domain.Entities;

namespace MiniTrade.Application.Abstractions.Persistence;

public interface IUserRepository
{
    Task<bool> AnyUsersExistAsync(CancellationToken ct);
    Task<User?> GetByIdAsync(Guid id, CancellationToken ct);
    Task<User?> GetByNormalizedUsernameAsync(string normalizedUsername, CancellationToken ct);
    Task<IReadOnlyList<User>> ListAsync(CancellationToken ct);
    Task<int> CountActiveAdminsAsync(CancellationToken ct);
    Task AddAsync(User user, CancellationToken ct);
}
