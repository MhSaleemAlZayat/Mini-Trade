using Microsoft.Extensions.Logging.Abstractions;
using MiniTrade.Application.Abstractions.Diagnostics;
using MiniTrade.Application.Abstractions.Persistence;
using MiniTrade.Application.Abstractions.Security;
using MiniTrade.Application.DTOs;
using MiniTrade.Application.Features.Settings;
using MiniTrade.Application.Validators;
using MiniTrade.Domain.Entities;
using MiniTrade.Domain.Enums;
using MiniTrade.Domain.ValueObjects;
using NSubstitute;

namespace MiniTrade.Application.Tests;

public sealed class SettingsHandlerTests
{
    private readonly ISettingsRepository _settingsRepo = Substitute.For<ISettingsRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly ICurrentUserService _currentUser = Substitute.For<ICurrentUserService>();
    private readonly IAppHealthService _healthService = Substitute.For<IAppHealthService>();

    [Fact]
    public async Task UpdateAppSettings_AsAdmin_UpdatesLanguageAndVat()
    {
        var settings = AppSettings.Create("Old Shop", null, null, "USD", "$", false, TaxRate.Zero, AppLanguage.En).Value;
        _settingsRepo.GetAsync(Arg.Any<CancellationToken>()).Returns(settings);
        _currentUser.IsAuthenticated.Returns(true);
        _currentUser.UserId.Returns(Guid.NewGuid());
        _currentUser.Role.Returns(UserRole.Admin);

        var handler = new UpdateAppSettingsHandler(
            _settingsRepo,
            _unitOfWork,
            _currentUser,
            new UpdateAppSettingsCommandValidator(),
            NullLogger<UpdateAppSettingsHandler>.Instance);

        var result = await handler.HandleAsync(
            new UpdateAppSettingsCommand("Vase Studio", "Cairo", "0100", "EGP", "ج.م", true, 14m, AppLanguage.Ar, true, @"C:\Backups"),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(AppLanguage.Ar, result.Value.UiLanguage);
        Assert.True(result.Value.TaxEnabled);
        Assert.Equal(14m, result.Value.DefaultTaxRatePercent);
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GetSystemHealth_WhenAuthenticated_ReturnsHealthDto()
    {
        _currentUser.IsAuthenticated.Returns(true);
        _currentUser.UserId.Returns(Guid.NewGuid());
        var expected = new SystemHealthDto(true, true, true, "0001_Initial", 4096, true, true, null, "logs");
        _healthService.CheckHealthAsync(Arg.Any<CancellationToken>()).Returns(expected);

        var handler = new GetSystemHealthHandler(_healthService, _currentUser);

        var result = await handler.HandleAsync(new GetSystemHealthQuery(), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.True(result.Value.IsHealthy);
    }
}
