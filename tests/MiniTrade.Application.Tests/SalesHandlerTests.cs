using Microsoft.Extensions.Logging.Abstractions;
using MiniTrade.Application.Abstractions.Diagnostics;
using MiniTrade.Application.Abstractions.Persistence;
using MiniTrade.Application.Abstractions.Security;
using MiniTrade.Application.Abstractions.Time;
using MiniTrade.Application.DTOs;
using MiniTrade.Application.Features.Sales;
using MiniTrade.Application.Validators;
using MiniTrade.Domain.Entities;
using MiniTrade.Domain.Enums;
using MiniTrade.Domain.ValueObjects;
using NSubstitute;

namespace MiniTrade.Application.Tests;

public sealed class SalesHandlerTests
{
    [Fact]
    public async Task CreateSalesInvoice_DuplicateItemLinesExceedingStock_IsRejectedBeforeTransaction()
    {
        var sales = Substitute.For<ISalesRepository>();
        var clients = Substitute.For<IClientRepository>();
        var items = Substitute.For<IItemRepository>();
        var settings = Substitute.For<ISettingsRepository>();
        var ledger = Substitute.For<ILedgerRepository>();
        var uow = Substitute.For<IUnitOfWork>();
        var currentUser = Substitute.For<ICurrentUserService>();
        var clock = Substitute.For<IDateTimeProvider>();
        var metrics = Substitute.For<IAppMetrics>();

        var userId = Guid.NewGuid();
        var now = new DateTimeOffset(2026, 12, 14, 12, 0, 0, TimeSpan.Zero);
        currentUser.IsAuthenticated.Returns(true);
        currentUser.UserId.Returns(userId);
        clock.UtcNow.Returns(now);

        var client = Client.Create("Walk-in", null, null, null, now).Value;
        var item = Item.Create(
            Sku.Create("BAT-01").Value, "Battery", "pcs", null,
            canPurchase: true, canManufacture: false, canSell: true,
            initialQuantity: 5m, initialUnitCost: Money.FromDecimal(3m),
            defaultSalePrice: Money.FromDecimal(6m), reorderLevel: 1m, now).Value;

        clients.GetByIdAsync(client.Id, Arg.Any<CancellationToken>()).Returns(client);
        items.GetByIdAsync(item.Id, Arg.Any<CancellationToken>()).Returns(item);
        settings.GetAsync(Arg.Any<CancellationToken>()).Returns((AppSettings?)null);

        var handler = new CreateSalesInvoiceHandler(
            sales, clients, items, settings, ledger, uow, currentUser, clock, metrics,
            new CreateSalesInvoiceCommandValidator(),
            NullLogger<CreateSalesInvoiceHandler>.Instance);

        // Two lines of 3 each = 6 requested, only 5 on hand
        var result = await handler.HandleAsync(
            new CreateSalesInvoiceCommand(
                client.Id,
                now,
                TaxMode.None,
                0m,
                0m,
                null,
                [
                    new SalesLineInputDto(item.Id, 3m, 6m),
                    new SalesLineInputDto(item.Id, 3m, 6m)
                ]),
            CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal("Inventory.InsufficientStock", result.Error.Code);
        await uow.DidNotReceive().BeginTransactionAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task CreateSalesInvoice_DisabledClient_IsRejected()
    {
        var sales = Substitute.For<ISalesRepository>();
        var clients = Substitute.For<IClientRepository>();
        var items = Substitute.For<IItemRepository>();
        var settings = Substitute.For<ISettingsRepository>();
        var ledger = Substitute.For<ILedgerRepository>();
        var uow = Substitute.For<IUnitOfWork>();
        var currentUser = Substitute.For<ICurrentUserService>();
        var clock = Substitute.For<IDateTimeProvider>();
        var metrics = Substitute.For<IAppMetrics>();

        var userId = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;
        currentUser.IsAuthenticated.Returns(true);
        currentUser.UserId.Returns(userId);
        clock.UtcNow.Returns(now);

        var client = Client.Create("Disabled Co", null, null, null, now).Value;
        client.SetActive(false);
        clients.GetByIdAsync(client.Id, Arg.Any<CancellationToken>()).Returns(client);

        var handler = new CreateSalesInvoiceHandler(
            sales, clients, items, settings, ledger, uow, currentUser, clock, metrics,
            new CreateSalesInvoiceCommandValidator(),
            NullLogger<CreateSalesInvoiceHandler>.Instance);

        var result = await handler.HandleAsync(
            new CreateSalesInvoiceCommand(
                client.Id,
                now,
                TaxMode.None,
                0m,
                0m,
                null,
                [new SalesLineInputDto(Guid.NewGuid(), 1m, 10m)]),
            CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal("Contacts.ClientInactive", result.Error.Code);
    }
}
