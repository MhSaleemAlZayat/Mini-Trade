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

public sealed record CreateInitialAdminCommand(
    string Username,
    string Password,
    string BusinessName,
    string CurrencyCode,
    string CurrencySymbol,
    AppLanguage UiLanguage);

public sealed class CreateInitialAdminHandler(
    IUserRepository users,
    ISettingsRepository settingsRepository,
    IUnitOfWork unitOfWork,
    IPasswordHasher passwordHasher,
    IDateTimeProvider clock,
    IValidator<CreateInitialAdminCommand> validator,
    ILogger<CreateInitialAdminHandler> logger)
{
    public async Task<Result<UserDto>> HandleAsync(CreateInitialAdminCommand command, CancellationToken ct)
    {
        var validation = await validator.ValidateToResultAsync(command, ct);
        if (validation.IsFailure)
        {
            return validation.Error;
        }

        if (await users.AnyUsersExistAsync(ct))
        {
            return Error.Conflict("Auth.AlreadyInitialized", "Initial administrator account already exists.");
        }

        var usernameResult = Username.Create(command.Username);
        if (usernameResult.IsFailure)
        {
            return usernameResult.Error;
        }

        var (hash, salt) = passwordHasher.HashPassword(command.Password);
        var userResult = User.Create(usernameResult.Value, hash, salt, UserRole.Admin, clock.UtcNow);
        if (userResult.IsFailure)
        {
            return userResult.Error;
        }

        var settingsResult = AppSettings.Create(
            command.BusinessName,
            address: null,
            phone: null,
            command.CurrencyCode,
            command.CurrencySymbol,
            taxEnabled: false,
            TaxRate.Zero,
            command.UiLanguage);

        if (settingsResult.IsFailure)
        {
            return settingsResult.Error;
        }

        await using var tx = await unitOfWork.BeginTransactionAsync(ct);
        await users.AddAsync(userResult.Value, ct);
        if (await settingsRepository.GetAsync(ct) is null)
        {
            await settingsRepository.AddAsync(settingsResult.Value, ct);
        }

        await unitOfWork.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        logger.LogInformation("Initialized application with admin user {UserId}", userResult.Value.Id);
        return userResult.Value.ToDto();
    }
}
