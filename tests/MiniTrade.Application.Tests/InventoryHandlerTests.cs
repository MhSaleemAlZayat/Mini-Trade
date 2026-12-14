using Microsoft.Extensions.Logging.Abstractions;
using MiniTrade.Application.Abstractions.Persistence;
using MiniTrade.Application.Abstractions.Security;
using MiniTrade.Application.Abstractions.Time;
using MiniTrade.Application.Features.Items;
using MiniTrade.Application.Validators;
using MiniTrade.Domain.Entities;
using MiniTrade.Domain.Enums;
using MiniTrade.Domain.ValueObjects;
using NSubstitute;

namespace MiniTrade.Application.Tests;

public sealed class InventoryHandlerTests
{
    private readonly IItemRepository _items = Substitute.For<IItemRepository>();
    private readonly ICategoryRepository _categories = Substitute.For<ICategoryRepository>();
    private readonly IItemTypeRepository _itemTypes = Substitute.For<IItemTypeRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly IDbTransactionScope _tx = Substitute.For<IDbTransactionScope>();
    private readonly ICurrentUserService _currentUser = Substitute.For<ICurrentUserService>();
    private readonly IDateTimeProvider _clock = Substitute.For<IDateTimeProvider>();

    public InventoryHandlerTests()
    {
        _unitOfWork.BeginTransactionAsync(Arg.Any<CancellationToken>()).Returns(_tx);
        _clock.UtcNow.Returns(new DateTimeOffset(2026, 12, 14, 4, 30, 0, TimeSpan.Zero));
        _currentUser.IsAuthenticated.Returns(true);
        _currentUser.UserId.Returns(Guid.NewGuid());
        _currentUser.Role.Returns(UserRole.Admin);
    }

    [Fact]
    public async Task CreateItem_WithOnTheFlyCategoriesAndTypes_CreatesNewTagsReusesExistingAndRecordsOpeningStock()
    {
        var existingCat = Category.Create(TagName.Create("Lighting").Value, null, _clock.UtcNow);
        _categories.GetByIdsAsync(Arg.Any<IReadOnlyCollection<Guid>>(), Arg.Any<CancellationToken>())
            .Returns([existingCat]);
        _categories.GetByNormalizedNameAsync("LIGHTING", Arg.Any<CancellationToken>()).Returns(existingCat);

        var handler = new CreateItemHandler(
            _items,
            _categories,
            _itemTypes,
            _unitOfWork,
            _currentUser,
            _clock,
            new CreateItemCommandValidator(),
            NullLogger<CreateItemHandler>.Instance);

        var result = await handler.HandleAsync(
            new CreateItemCommand(
                "VAS-100",
                "LED Wood Vase",
                "pcs",
                "Handcrafted lamp vase",
                CanPurchase: false,
                CanManufacture: true,
                CanSell: true,
                InitialQuantity: 5m,
                InitialUnitCost: 8.50m,
                DefaultSalePrice: 20m,
                ReorderLevel: 2m,
                CategoryIds: [existingCat.Id],
                NewCategoryNames: ["Lighting", "Home Decor"],
                ItemTypeIds: null,
                NewItemTypeNames: ["Handmade", "Electrical"]),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(2, result.Value.Categories.Count);
        Assert.Equal(2, result.Value.ItemTypes.Count);
        await _categories.Received(1).AddAsync(Arg.Is<Category>(c => c.Name == "Home Decor"), Arg.Any<CancellationToken>());
        await _itemTypes.Received(2).AddAsync(Arg.Any<ItemType>(), Arg.Any<CancellationToken>());
        await _items.Received(1).AddStockMovementAsync(Arg.Is<StockMovement>(m => m.QuantityDelta == 5m), Arg.Any<CancellationToken>());
        await _tx.Received(1).CommitAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task CreateItem_WithDuplicateSku_ReturnsConflict()
    {
        var existing = Item.Create(
            Sku.Create("LMP-01").Value, "Lamp", "pcs", null,
            true, false, true, 0m, Money.Zero, Money.FromDecimal(5m), 1m, _clock.UtcNow).Value;

        _items.GetByNormalizedSkuAsync("LMP-01", Arg.Any<CancellationToken>()).Returns(existing);

        var handler = new CreateItemHandler(
            _items, _categories, _itemTypes, _unitOfWork, _currentUser, _clock,
            new CreateItemCommandValidator(), NullLogger<CreateItemHandler>.Instance);

        var result = await handler.HandleAsync(
            new CreateItemCommand("lmp-01", "Another Lamp", "pcs", null, true, false, true, 0m, 0m, 5m, 1m),
            CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal("Inventory.DuplicateSku", result.Error.Code);
    }

    [Fact]
    public async Task DeleteCategory_WhenAssignedToItem_ReturnsConflict()
    {
        var category = Category.Create(TagName.Create("Raw Materials").Value, null, _clock.UtcNow);
        _categories.GetByIdAsync(category.Id, Arg.Any<CancellationToken>()).Returns(category);
        _categories.IsAssignedToAnyItemAsync(category.Id, Arg.Any<CancellationToken>()).Returns(true);

        var handler = new DeleteCategoryHandler(_categories, _unitOfWork, _currentUser);
        var result = await handler.HandleAsync(new DeleteCategoryCommand(category.Id), CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal("Catalog.TagInUse", result.Error.Code);
    }

    [Fact]
    public async Task GetOrCreateItemType_WhenExistsCaseInsensitive_ReusesExistingWithoutAdding()
    {
        var existing = ItemType.Create(TagName.Create("Fragile").Value, null, _clock.UtcNow);
        _itemTypes.GetByNormalizedNameAsync("FRAGILE", Arg.Any<CancellationToken>()).Returns(existing);

        var handler = new GetOrCreateItemTypeHandler(_itemTypes, _unitOfWork, _currentUser, _clock);
        var result = await handler.HandleAsync(new GetOrCreateItemTypeCommand("  fragile "), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(existing.Id, result.Value.Id);
        await _itemTypes.DidNotReceive().AddAsync(Arg.Any<ItemType>(), Arg.Any<CancellationToken>());
    }
}
