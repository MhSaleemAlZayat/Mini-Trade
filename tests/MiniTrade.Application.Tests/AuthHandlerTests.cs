using Microsoft.Extensions.Logging.Abstractions;
using MiniTrade.Application.Abstractions.Diagnostics;
using MiniTrade.Application.Abstractions.Persistence;
using MiniTrade.Application.Abstractions.Security;
using MiniTrade.Application.Abstractions.Time;
using MiniTrade.Application.Features.Auth;
using MiniTrade.Application.Validators;
using MiniTrade.Domain.Entities;
using MiniTrade.Domain.Enums;
using MiniTrade.Domain.ValueObjects;
using NSubstitute;

namespace MiniTrade.Application.Tests;

public sealed class AuthHandlerTests
{
    private readonly IUserRepository _users = Substitute.For<IUserRepository>();
    private readonly ISettingsRepository _settings = Substitute.For<ISettingsRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly IDbTransactionScope _tx = Substitute.For<IDbTransactionScope>();
    private readonly IPasswordHasher _hasher = Substitute.For<IPasswordHasher>();
    private readonly ICurrentUserService _currentUser = Substitute.For<ICurrentUserService>();
    private readonly IAppMetrics _metrics = Substitute.For<IAppMetrics>();
    private readonly IDateTimeProvider _clock = Substitute.For<IDateTimeProvider>();

    public AuthHandlerTests()
    {
        _unitOfWork.BeginTransactionAsync(Arg.Any<CancellationToken>()).Returns(_tx);
        _clock.UtcNow.Returns(new DateTimeOffset(2026, 12, 14, 2, 0, 0, TimeSpan.Zero));
        _hasher.HashPassword(Arg.Any<string>()).Returns(("hash123", "salt123"));
    }

    [Fact]
    public async Task CreateInitialAdmin_WhenEmpty_CreatesAdminAndSettingsAtomically()
    {
        _users.AnyUsersExistAsync(Arg.Any<CancellationToken>()).Returns(false);
        var handler = new CreateInitialAdminHandler(
            _users,
            _settings,
            _unitOfWork,
            _hasher,
            _clock,
            new CreateInitialAdminCommandValidator(),
            NullLogger<CreateInitialAdminHandler>.Instance);

        var result = await handler.HandleAsync(
            new CreateInitialAdminCommand("admin", "StrongPass1", "Mini Trade", "USD", "$", AppLanguage.Ar),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal("admin", result.Value.Username);
        Assert.Equal(UserRole.Admin, result.Value.Role);
        await _users.Received(1).AddAsync(Arg.Any<User>(), Arg.Any<CancellationToken>());
        await _settings.Received(1).AddAsync(Arg.Any<AppSettings>(), Arg.Any<CancellationToken>());
        await _tx.Received(1).CommitAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task CreateInitialAdmin_WhenUsersExist_ReturnsConflict()
    {
        _users.AnyUsersExistAsync(Arg.Any<CancellationToken>()).Returns(true);
        var handler = new CreateInitialAdminHandler(
            _users,
            _settings,
            _unitOfWork,
            _hasher,
            _clock,
            new CreateInitialAdminCommandValidator(),
            NullLogger<CreateInitialAdminHandler>.Instance);

        var result = await handler.HandleAsync(
            new CreateInitialAdminCommand("admin", "StrongPass1", "Mini Trade", "USD", "$", AppLanguage.En),
            CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal("Auth.AlreadyInitialized", result.Error.Code);
    }

    [Fact]
    public async Task Login_WithValidActiveUser_ReturnsSessionAndRecordsMetric()
    {
        var user = User.Create(Username.Create("admin").Value, "hash", "salt", UserRole.Admin, _clock.UtcNow).Value;
        _users.GetByNormalizedUsernameAsync("ADMIN", Arg.Any<CancellationToken>()).Returns(user);
        _hasher.VerifyPassword("Secret123", "hash", "salt").Returns(true);

        var handler = new LoginHandler(
            _users,
            _hasher,
            _metrics,
            new LoginCommandValidator(),
            NullLogger<LoginHandler>.Instance);

        var result = await handler.HandleAsync(new LoginCommand("admin", "Secret123"), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(user.Id, result.Value.UserId);
        _metrics.Received(1).RecordLoginAttempt(true);
    }

    [Fact]
    public async Task Login_WithInactiveUser_ReturnsForbiddenAndRecordsFailure()
    {
        var user = User.Create(Username.Create("staff1").Value, "hash", "salt", UserRole.Staff, _clock.UtcNow).Value;
        user.SetActive(false);
        _users.GetByNormalizedUsernameAsync("STAFF1", Arg.Any<CancellationToken>()).Returns(user);
        _hasher.VerifyPassword("Secret123", "hash", "salt").Returns(true);

        var handler = new LoginHandler(
            _users,
            _hasher,
            _metrics,
            new LoginCommandValidator(),
            NullLogger<LoginHandler>.Instance);

        var result = await handler.HandleAsync(new LoginCommand("staff1", "Secret123"), CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal("Auth.UserInactive", result.Error.Code);
        _metrics.Received(1).RecordLoginAttempt(false);
    }

    [Fact]
    public async Task ToggleUserActive_DeactivatingLastAdmin_ReturnsValidationError()
    {
        var otherAdmin = User.Create(Username.Create("admin2").Value, "h", "s", UserRole.Admin, _clock.UtcNow).Value;
        _currentUser.IsAuthenticated.Returns(true);
        _currentUser.UserId.Returns(Guid.NewGuid());
        _currentUser.Role.Returns(UserRole.Admin);
        _users.GetByIdAsync(otherAdmin.Id, Arg.Any<CancellationToken>()).Returns(otherAdmin);
        _users.CountActiveAdminsAsync(Arg.Any<CancellationToken>()).Returns(1);

        var handler = new ToggleUserActiveHandler(
            _users,
            _unitOfWork,
            _currentUser,
            NullLogger<ToggleUserActiveHandler>.Instance);

        var result = await handler.HandleAsync(new ToggleUserActiveCommand(otherAdmin.Id, false), CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal("Auth.LastAdminRequired", result.Error.Code);
    }

    [Fact]
    public async Task CreateUser_WhenNonAdmin_ReturnsForbidden()
    {
        _currentUser.IsAuthenticated.Returns(true);
        _currentUser.UserId.Returns(Guid.NewGuid());
        _currentUser.Role.Returns(UserRole.Staff);

        var handler = new CreateUserHandler(
            _users,
            _unitOfWork,
            _hasher,
            _currentUser,
            _clock,
            new CreateUserCommandValidator(),
            NullLogger<CreateUserHandler>.Instance);

        var result = await handler.HandleAsync(
            new CreateUserCommand("newuser", "StrongPass1", UserRole.Staff),
            CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal("Auth.AdminRequired", result.Error.Code);
    }
}
