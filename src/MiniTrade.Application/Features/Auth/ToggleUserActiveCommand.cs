using Microsoft.Extensions.Logging;
using MiniTrade.Application.Abstractions.Persistence;
using MiniTrade.Application.Abstractions.Security;
using MiniTrade.Application.Common;
using MiniTrade.Application.DTOs;
using MiniTrade.Domain.Common;
using MiniTrade.Domain.Enums;

namespace MiniTrade.Application.Features.Auth;

public sealed record ToggleUserActiveCommand(Guid TargetUserId, bool IsActive);

public sealed class ToggleUserActiveHandler(
    IUserRepository users,
    IUnitOfWork unitOfWork,
    ICurrentUserService currentUser,
    ILogger<ToggleUserActiveHandler> logger)
{
    public async Task<Result<UserDto>> HandleAsync(ToggleUserActiveCommand command, CancellationToken ct)
    {
        var admin = AuthGuard.EnsureAdmin(currentUser);
        if (admin.IsFailure)
        {
            return admin.Error;
        }

        if (!command.IsActive && command.TargetUserId == currentUser.UserId)
        {
            return Error.Validation("Auth.CannotDeactivateSelf", "You cannot deactivate your own active account.");
        }

        var target = await users.GetByIdAsync(command.TargetUserId, ct);
        if (target is null)
        {
            return Error.NotFound("Auth.UserNotFound", "User account was not found.");
        }

        if (!command.IsActive && target.Role == UserRole.Admin && target.IsActive)
        {
            var activeAdmins = await users.CountActiveAdminsAsync(ct);
            if (activeAdmins <= 1)
            {
                return Error.Validation("Auth.LastAdminRequired", "At least one active administrator account is required.");
            }
        }

        target.SetActive(command.IsActive);
        await unitOfWork.SaveChangesAsync(ct);

        logger.LogInformation(
            "Admin {AdminId} set user {UserId} active status to {IsActive}",
            currentUser.UserId,
            target.Id,
            command.IsActive);

        return target.ToDto();
    }
}
