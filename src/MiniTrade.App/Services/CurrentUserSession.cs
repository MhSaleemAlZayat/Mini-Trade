using MiniTrade.Application.Abstractions.Security;
using MiniTrade.Application.DTOs;
using MiniTrade.Domain.Enums;

namespace MiniTrade.App.Services;

public sealed class CurrentUserSession : ICurrentUserService
{
    public Guid? UserId { get; private set; }
    public string? Username { get; private set; }
    public UserRole? Role { get; private set; }
    public bool IsAuthenticated => UserId.HasValue;

    public void SignIn(AuthSessionDto session)
    {
        UserId = session.UserId;
        Username = session.Username;
        Role = session.Role;
    }

    public void SignOut()
    {
        UserId = null;
        Username = null;
        Role = null;
    }
}
