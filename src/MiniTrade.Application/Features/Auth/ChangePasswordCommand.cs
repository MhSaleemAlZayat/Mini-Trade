using FluentValidation;
using Microsoft.Extensions.Logging;
using MiniTrade.Application.Abstractions.Persistence;
using MiniTrade.Application.Abstractions.Security;
using MiniTrade.Application.Common;
using MiniTrade.Application.Validators;
using MiniTrade.Domain.Common;

namespace MiniTrade.Application.Features.Auth;

public sealed record ChangePasswordCommand(string CurrentPassword, string NewPassword);

public sealed class ChangePasswordHandler(
    IUserRepository users,
    IUnitOfWork unitOfWork,
    IPasswordHasher passwordHasher,
    ICurrentUserService currentUser,
    IValidator<ChangePasswordCommand> validator,
    ILogger<ChangePasswordHandler> logger)
{
    public async Task<Result> HandleAsync(ChangePasswordCommand command, CancellationToken ct)
    {
        var auth = AuthGuard.EnsureAuthenticated(currentUser);
        if (auth.IsFailure)
        {
            return auth;
        }

        var validation = await validator.ValidateToResultAsync(command, ct);
        if (validation.IsFailure)
        {
            return validation;
        }

        var user = await users.GetByIdAsync(currentUser.UserId!.Value, ct);
        if (user is null)
        {
            return Error.NotFound("Auth.UserNotFound", "User account was not found.");
        }

        if (!passwordHasher.VerifyPassword(command.CurrentPassword, user.PasswordHash, user.PasswordSalt))
        {
            return Error.Unauthorized("Auth.WrongCurrentPassword", "Current password is incorrect.");
        }

        var (hash, salt) = passwordHasher.HashPassword(command.NewPassword);
        var changeResult = user.ChangePassword(hash, salt);
        if (changeResult.IsFailure)
        {
            return changeResult;
        }

        await unitOfWork.SaveChangesAsync(ct);
        logger.LogInformation("User {UserId} changed password", user.Id);
        return Result.Success();
    }
}
