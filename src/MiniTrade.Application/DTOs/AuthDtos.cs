using MiniTrade.Domain.Enums;

namespace MiniTrade.Application.DTOs;

public sealed record UserDto(
    Guid Id,
    string Username,
    UserRole Role,
    bool IsActive,
    DateTimeOffset CreatedAtUtc);

public sealed record AuthSessionDto(
    Guid UserId,
    string Username,
    UserRole Role);
