using MiniTrade.Application.Abstractions.Persistence;
using MiniTrade.Application.Abstractions.Security;
using MiniTrade.Application.Abstractions.Time;
using MiniTrade.Application.Features.Contacts;
using MiniTrade.Application.Validators;
using MiniTrade.Domain.Entities;
using MiniTrade.Domain.Enums;
using NSubstitute;

namespace MiniTrade.Application.Tests;

public sealed class ContactHandlerTests
{
    private readonly IStoreRepository _stores = Substitute.For<IStoreRepository>();
    private readonly IClientRepository _clients = Substitute.For<IClientRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly ICurrentUserService _currentUser = Substitute.For<ICurrentUserService>();
    private readonly IDateTimeProvider _clock = Substitute.For<IDateTimeProvider>();

    public ContactHandlerTests()
    {
        _currentUser.IsAuthenticated.Returns(true);
        _currentUser.UserId.Returns(Guid.NewGuid());
        _currentUser.Role.Returns(UserRole.Admin);
        _clock.UtcNow.Returns(new DateTimeOffset(2026, 12, 14, 5, 5, 0, TimeSpan.Zero));
    }

    [Fact]
    public async Task CreateStore_WithDuplicateName_ReturnsConflict()
    {
        var existing = Store.Create("Wood Market", null, null, null, _clock.UtcNow).Value;
        _stores.GetByNormalizedNameAsync("WOOD MARKET", Arg.Any<CancellationToken>()).Returns(existing);

        var handler = new CreateStoreHandler(_stores, _unitOfWork, _currentUser, _clock, new CreateStoreCommandValidator());
        var result = await handler.HandleAsync(new CreateStoreCommand("  wood market "), CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal("Contacts.DuplicateName", result.Error.Code);
    }

    [Fact]
    public async Task DeleteClient_WhenHasOperationalHistory_ReturnsConflict()
    {
        var client = Client.Create("Ahmed", null, null, null, _clock.UtcNow).Value;
        _clients.GetByIdAsync(client.Id, Arg.Any<CancellationToken>()).Returns(client);
        _clients.HasOperationalHistoryAsync(client.Id, Arg.Any<CancellationToken>()).Returns(true);

        var handler = new DeleteClientHandler(_clients, _unitOfWork, _currentUser);
        var result = await handler.HandleAsync(new DeleteClientCommand(client.Id), CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal("Contacts.HasHistory", result.Error.Code);
    }
}
