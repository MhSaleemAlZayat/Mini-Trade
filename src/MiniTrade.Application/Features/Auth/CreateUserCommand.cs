using FluentValidation;
using Microsoft.Extensions.Logging;
using MiniTrade.Application.Abstractions.Persistence;
using MiniTrade.Application.Abstractions.Security;
using MiniTrade.Application.Abstractions.Time;
using MiniTrade.Application.Common;
using MiniTrade.Application.DTOs;
using MiniTrade.Application.Validators;
using MiniTrade.Domain.Common;
using MiniTrade.Domain.Entities;
using MiniTrade.Domain.Enums;
using MiniTrade.Domain.ValueObjects;

namespace MiniTrade.Application.Features.Auth;

public sealed record CreateUserCommand(string Username, string Password, UserRole Role);

public sealed class CreateUserHandler(
    IUserRepository users,
    IUnitOfWork unitOfWork,
    IPasswordHasher passwordHasher,
    ICurrentUserService currentUser,
    IDateTimeProvider clock,
    IValidator<CreateUserCommand> validator,
    ILogger<CreateUserHandler> logger)
{
    public async Task<Result<UserDto>> HandleAsync(CreateUserCommand command, CancellationToken ct)
    {
        var admin = AuthGuard.EnsureAdmin(currentUser);
        if (admin.IsFailure)
        {
            return admin.Error;
        }

        var validation = await validator.ValidateToResultAsync(command, ct);
        if (validation.IsFailure)
        {
            return validation.Error;
        }

        var usernameResult = Username.Create(command.Username);
        if (usernameResult.IsFailure)
        {
            return usernameResult.Error;
        }

        if (await users.GetByNormalizedUsernameAsync(usernameResult.Value.Normalized, ct) is not null)
        {
            return Error.Conflict("Auth.UsernameTaken", "Username is already taken.");
        }

        var (hash, salt) = passwordHasher.HashPassword(command.Password);
        var userResult = User.Create(usernameResult.Value, hash, salt, command.Role, clock.UtcNow);
        if (userResult.IsFailure)
        {
            return userResult.Error;
        }

        await users.AddAsync(userResult.Value, ct);
        await unitOfWork.SaveChangesAsync(ct);

        logger.LogInformation("Admin {AdminId} created user {UserId}", currentUser.UserId, userResult.Value.Id);
        return userResult.Value.ToDto();
    }
}
