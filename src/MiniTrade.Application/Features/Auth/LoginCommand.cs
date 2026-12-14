using FluentValidation;
using Microsoft.Extensions.Logging;
using MiniTrade.Application.Abstractions.Diagnostics;
using MiniTrade.Application.Abstractions.Persistence;
using MiniTrade.Application.Abstractions.Security;
using MiniTrade.Application.DTOs;
using MiniTrade.Application.Validators;
using MiniTrade.Domain.Common;

namespace MiniTrade.Application.Features.Auth;

public sealed record LoginCommand(string Username, string Password);

public sealed class LoginHandler(
    IUserRepository users,
    IPasswordHasher passwordHasher,
    IAppMetrics metrics,
    IValidator<LoginCommand> validator,
    ILogger<LoginHandler> logger)
{
    public async Task<Result<AuthSessionDto>> HandleAsync(LoginCommand command, CancellationToken ct)
    {
        var validation = await validator.ValidateToResultAsync(command, ct);
        if (validation.IsFailure)
        {
            metrics.RecordLoginAttempt(false);
            return validation.Error;
        }

        var normalized = command.Username.Trim().ToUpperInvariant();
        var user = await users.GetByNormalizedUsernameAsync(normalized, ct);
        if (user is null || !passwordHasher.VerifyPassword(command.Password, user.PasswordHash, user.PasswordSalt))
        {
            metrics.RecordLoginAttempt(false);
            logger.LogWarning("Failed login attempt for normalized user {NormalizedUsername}", normalized);
            return Error.Unauthorized("Auth.InvalidCredentials", "Invalid username or password.");
        }

        if (!user.IsActive)
        {
            metrics.RecordLoginAttempt(false);
            logger.LogWarning("Inactive user {UserId} attempted login", user.Id);
            return Error.Forbidden("Auth.UserInactive", "This user account is deactivated.");
        }

        metrics.RecordLoginAttempt(true);
        logger.LogInformation("User {UserId} signed in", user.Id);
        return new AuthSessionDto(user.Id, user.Username, user.Role);
    }
}
