using MiniTrade.Domain.Common;
using MiniTrade.Domain.Enums;
using MiniTrade.Domain.ValueObjects;

namespace MiniTrade.Domain.Entities;

/// <summary>
/// Local application user authenticated with username and salted password hash.
/// </summary>
public sealed class User : Entity<Guid>
{
    private User()
    {
    }

    private User(
        Guid id,
        string username,
        string normalizedUsername,
        string passwordHash,
        string passwordSalt,
        UserRole role,
        bool isActive,
        DateTimeOffset createdAtUtc) : base(id)
    {
        Username = username;
        NormalizedUsername = normalizedUsername;
        PasswordHash = passwordHash;
        PasswordSalt = passwordSalt;
        Role = role;
        IsActive = isActive;
        CreatedAtUtc = createdAtUtc;
    }

    public string Username { get; private set; } = string.Empty;
    public string NormalizedUsername { get; private set; } = string.Empty;
    public string PasswordHash { get; private set; } = string.Empty;
    public string PasswordSalt { get; private set; } = string.Empty;
    public UserRole Role { get; private set; }
    public bool IsActive { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }

    public static Result<User> Create(
        Username username,
        string passwordHash,
        string passwordSalt,
        UserRole role,
        DateTimeOffset createdAtUtc)
    {
        if (string.IsNullOrWhiteSpace(passwordHash) || string.IsNullOrWhiteSpace(passwordSalt))
        {
            return Error.Validation("Auth.InvalidHash", "Password hash and salt are required.");
        }

        return new User(
            Guid.NewGuid(),
            username.Value,
            username.Normalized,
            passwordHash,
            passwordSalt,
            role,
            isActive: true,
            createdAtUtc);
    }

    public Result ChangePassword(string newPasswordHash, string newPasswordSalt)
    {
        if (string.IsNullOrWhiteSpace(newPasswordHash) || string.IsNullOrWhiteSpace(newPasswordSalt))
        {
            return Error.Validation("Auth.InvalidHash", "Password hash and salt are required.");
        }

        PasswordHash = newPasswordHash;
        PasswordSalt = newPasswordSalt;
        return Result.Success();
    }

    public void SetActive(bool isActive) => IsActive = isActive;
}
