using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.DependencyInjection;
using MiniTrade.App.Services;
using MiniTrade.Application.DTOs;
using MiniTrade.Application.Features.Items;
using MiniTrade.Domain.Common;

namespace MiniTrade.App.ViewModels;

public sealed partial class SelectableTagItem(Guid id, string name, bool isSelected = false) : ObservableObject
{
    public Guid Id { get; } = id;
    public string Name { get; } = name;

    [ObservableProperty] private bool _isSelected = isSelected;
}

public sealed record ItemRowModel(ItemSummaryDto Source)
{
    public Guid Id => Source.Id;
    public string Sku => Source.Sku;
    public string Name => Source.Name;
    public string Unit => Source.Unit;
    public decimal QuantityOnHand => Source.QuantityOnHand;
    public decimal AvgUnitCost => Source.AvgUnitCost;
    public decimal DefaultSalePrice => Source.DefaultSalePrice;
    public bool IsLowStock => Source.IsLowStock;
    public bool IsActive => Source.IsActive;
    public string CategoriesDisplay => string.Join(", ", Source.Categories.Select(c => c.Name));
    public string ItemTypesDisplay => string.Join(", ", Source.ItemTypes.Select(t => t.Name));
}

public enum TagKind
{
    Category = 0,
    ItemType = 1
}

public sealed partial class TagManagerViewModel : ObservableObject
{
    private readonly TagKind _kind;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILocalizationService _localization;
    private readonly IDialogService _dialogs;
    private readonly Func<Task> _onTagsChanged;

    [ObservableProperty] private Guid? _editingId;
    [ObservableProperty] private string _nameInput = string.Empty;
    [ObservableProperty] private string _descriptionInput = string.Empty;
    [ObservableProperty] private string? _statusMessage;

    public TagManagerViewModel(
        TagKind kind,
        IServiceScopeFactory scopeFactory,
        ILocalizationService localization,
        IDialogService dialogs,
        Func<Task> onTagsChanged)
    {
        _kind = kind;
        _scopeFactory = scopeFactory;
        _localization = localization;
        _dialogs = dialogs;
        _onTagsChanged = onTagsChanged;
    }

    public ObservableCollection<CatalogTagDto> Tags { get; } = [];

    [RelayCommand]
    public async Task LoadAsync()
    {
        await using var scope = _scopeFactory.CreateAsyncScope();
        var result = _kind == TagKind.Category
            ? await scope.ServiceProvider.GetRequiredService<ListCategoriesHandler>()
                .HandleAsync(new ListCategoriesQuery(IncludeInactive: true), CancellationToken.None)
            : await scope.ServiceProvider.GetRequiredService<ListItemTypesHandler>()
                .HandleAsync(new ListItemTypesQuery(IncludeInactive: true), CancellationToken.None);

        if (result.IsFailure)
        {
            StatusMessage = _localization.TranslateError(result.Error);
            return;
        }

        Tags.Clear();
        foreach (var tag in result.Value)
        {
            Tags.Add(tag);
        }
    }

    [RelayCommand]
    private async Task SaveAsync()
    {
        StatusMessage = null;
        await using var scope = _scopeFactory.CreateAsyncScope();

        Result<CatalogTagDto> result;
        if (_kind == TagKind.Category)
        {
            result = EditingId.HasValue
                ? await scope.ServiceProvider.GetRequiredService<UpdateCategoryHandler>()
                    .HandleAsync(new UpdateCategoryCommand(EditingId.Value, NameInput, DescriptionInput), CancellationToken.None)
                : await scope.ServiceProvider.GetRequiredService<CreateCategoryHandler>()
                    .HandleAsync(new CreateCategoryCommand(NameInput, DescriptionInput), CancellationToken.None);
        }
        else
        {
            result = EditingId.HasValue
                ? await scope.ServiceProvider.GetRequiredService<UpdateItemTypeHandler>()
                    .HandleAsync(new UpdateItemTypeCommand(EditingId.Value, NameInput, DescriptionInput), CancellationToken.None)
                : await scope.ServiceProvider.GetRequiredService<CreateItemTypeHandler>()
                    .HandleAsync(new CreateItemTypeCommand(NameInput, DescriptionInput), CancellationToken.None);
        }

        if (result.IsFailure)
        {
            StatusMessage = _localization.TranslateError(result.Error);
            return;
        }

        ClearEditor();
        StatusMessage = _localization.GetString("Common.SavedSuccess", "Saved.");
        await LoadAsync();
        await _onTagsChanged();
    }

    [RelayCommand]
    private void Edit(CatalogTagDto? tag)
    {
        if (tag is null) return;
        EditingId = tag.Id;
        NameInput = tag.Name;
        DescriptionInput = tag.Description ?? string.Empty;
        StatusMessage = null;
    }

    [RelayCommand]
    private void ClearEditor()
    {
        EditingId = null;
        NameInput = string.Empty;
        DescriptionInput = string.Empty;
    }

    [RelayCommand]
    private async Task ToggleActiveAsync(CatalogTagDto? tag)
    {
        if (tag is null) return;
        StatusMessage = null;
        await using var scope = _scopeFactory.CreateAsyncScope();

        var result = _kind == TagKind.Category
            ? await scope.ServiceProvider.GetRequiredService<ArchiveCategoryHandler>()
                .HandleAsync(new ArchiveCategoryCommand(tag.Id, !tag.IsActive), CancellationToken.None)
            : await scope.ServiceProvider.GetRequiredService<ArchiveItemTypeHandler>()
                .HandleAsync(new ArchiveItemTypeCommand(tag.Id, !tag.IsActive), CancellationToken.None);

        if (result.IsFailure)
        {
            StatusMessage = _localization.TranslateError(result.Error);
            return;
        }

        await LoadAsync();
        await _onTagsChanged();
    }

    [RelayCommand]
    private async Task DeleteAsync(CatalogTagDto? tag)
    {
        if (tag is null) return;

        var message = string.Format(
            _localization.GetString("Common.ConfirmDeleteMessage", "Are you sure you want to permanently delete '{0}'?"),
            tag.Name);
        var title = _localization.GetString("Common.ConfirmDeleteTitle", "Confirm Deletion");
        if (!_dialogs.Confirm(message, title))
        {
            return;
        }

        StatusMessage = null;
        await using var scope = _scopeFactory.CreateAsyncScope();

        var result = _kind == TagKind.Category
            ? await scope.ServiceProvider.GetRequiredService<DeleteCategoryHandler>()
                .HandleAsync(new DeleteCategoryCommand(tag.Id), CancellationToken.None)
            : await scope.ServiceProvider.GetRequiredService<DeleteItemTypeHandler>()
                .HandleAsync(new DeleteItemTypeCommand(tag.Id), CancellationToken.None);

        if (result.IsFailure)
        {
            StatusMessage = _localization.TranslateError(result.Error);
            return;
        }

        if (EditingId == tag.Id)
        {
            ClearEditor();
        }

        await LoadAsync();
        await _onTagsChanged();
    }
}

public sealed partial class InventoryViewModel : ObservableObject
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILocalizationService _localization;

    [ObservableProperty] private string _searchText = string.Empty;
    [ObservableProperty] private bool _lowStockOnly;
    [ObservableProperty] private string? _statusMessage;

    [ObservableProperty] private Guid? _editingItemId;
    [ObservableProperty] private string _skuInput = string.Empty;
    [ObservableProperty] private string _nameInput = string.Empty;
    [ObservableProperty] private string _unitInput = "pcs";
    [ObservableProperty] private string _descriptionInput = string.Empty;
    [ObservableProperty] private bool _canPurchase = true;
    [ObservableProperty] private bool _canManufacture;
    [ObservableProperty] private bool _canSell = true;
    [ObservableProperty] private string _initialQtyText = "0";
    [ObservableProperty] private string _initialCostText = "0";
    [ObservableProperty] private string _salePriceText = "0";
    [ObservableProperty] private string _reorderLevelText = "0";
    [ObservableProperty] private string _newCategoryOnFly = string.Empty;
    [ObservableProperty] private string _newTypeOnFly = string.Empty;

    [ObservableProperty] private string? _selectedItemNameForHistory;

    public InventoryViewModel(
        IServiceScopeFactory scopeFactory,
        ILocalizationService localization,
        IDialogService dialogs)
    {
        _scopeFactory = scopeFactory;
        _localization = localization;
        CategoriesManager = new TagManagerViewModel(TagKind.Category, scopeFactory, localization, dialogs, RefreshTagPickersAsync);
        TypesManager = new TagManagerViewModel(TagKind.ItemType, scopeFactory, localization, dialogs, RefreshTagPickersAsync);
    }

    public bool IsCreatingNew => !EditingItemId.HasValue;

    public TagManagerViewModel CategoriesManager { get; }
    public TagManagerViewModel TypesManager { get; }

    public ObservableCollection<ItemRowModel> Items { get; } = [];
    public ObservableCollection<SelectableTagItem> FilterCategories { get; } = [];
    public ObservableCollection<SelectableTagItem> FilterItemTypes { get; } = [];
    public ObservableCollection<SelectableTagItem> EditorCategories { get; } = [];
    public ObservableCollection<SelectableTagItem> EditorItemTypes { get; } = [];
    public ObservableCollection<StockMovementDto> StockMovements { get; } = [];

    partial void OnEditingItemIdChanged(Guid? value) => OnPropertyChanged(nameof(IsCreatingNew));

    public async Task InitializeAsync()
    {
        await CategoriesManager.LoadAsync();
        await TypesManager.LoadAsync();
        await RefreshTagPickersAsync();
        await RefreshItemsAsync();
    }

    [RelayCommand]
    public async Task RefreshItemsAsync()
    {
        StatusMessage = null;
        var catIds = FilterCategories.Where(c => c.IsSelected).Select(c => c.Id).ToList();
        var typeIds = FilterItemTypes.Where(t => t.IsSelected).Select(t => t.Id).ToList();

        await using var scope = _scopeFactory.CreateAsyncScope();
        var handler = scope.ServiceProvider.GetRequiredService<ListItemsHandler>();
        var result = await handler.HandleAsync(
            new ListItemsQuery(new ItemFilter(
                Search: SearchText,
                LowStockOnly: LowStockOnly,
                CategoryIds: catIds.Count > 0 ? catIds : null,
                ItemTypeIds: typeIds.Count > 0 ? typeIds : null,
                IncludeInactive: true)),
            CancellationToken.None);

        if (result.IsFailure)
        {
            StatusMessage = _localization.TranslateError(result.Error);
            return;
        }

        Items.Clear();
        foreach (var item in result.Value)
        {
            Items.Add(new ItemRowModel(item));
        }
    }

    [RelayCommand]
    public async Task AddCategoryOnTheFlyAsync()
    {
        if (string.IsNullOrWhiteSpace(NewCategoryOnFly)) return;
        StatusMessage = null;

        await using var scope = _scopeFactory.CreateAsyncScope();
        var result = await scope.ServiceProvider.GetRequiredService<GetOrCreateCategoryHandler>()
            .HandleAsync(new GetOrCreateCategoryCommand(NewCategoryOnFly), CancellationToken.None);

        if (result.IsFailure)
        {
            StatusMessage = _localization.TranslateError(result.Error);
            return;
        }

        NewCategoryOnFly = string.Empty;
        var selectedIds = EditorCategories.Where(c => c.IsSelected).Select(c => c.Id).Append(result.Value.Id).ToHashSet();
        await CategoriesManager.LoadAsync();
        await RefreshTagPickersAsync(selectedIds, null);
    }

    [RelayCommand]
    public async Task AddTypeOnTheFlyAsync()
    {
        if (string.IsNullOrWhiteSpace(NewTypeOnFly)) return;
        StatusMessage = null;

        await using var scope = _scopeFactory.CreateAsyncScope();
        var result = await scope.ServiceProvider.GetRequiredService<GetOrCreateItemTypeHandler>()
            .HandleAsync(new GetOrCreateItemTypeCommand(NewTypeOnFly), CancellationToken.None);

        if (result.IsFailure)
        {
            StatusMessage = _localization.TranslateError(result.Error);
            return;
        }

        NewTypeOnFly = string.Empty;
        var selectedIds = EditorItemTypes.Where(t => t.IsSelected).Select(t => t.Id).Append(result.Value.Id).ToHashSet();
        await TypesManager.LoadAsync();
        await RefreshTagPickersAsync(null, selectedIds);
    }

    [RelayCommand]
    private async Task SaveItemAsync()
    {
        StatusMessage = null;

        if (!TryParseDecimal(InitialQtyText, out var initQty) ||
            !TryParseDecimal(InitialCostText, out var initCost) ||
            !TryParseDecimal(SalePriceText, out var salePrice) ||
            !TryParseDecimal(ReorderLevelText, out var reorder))
        {
            StatusMessage = _localization.GetString("Error.Inventory.NegativeValuesNotAllowed", "Invalid numeric value.");
            return;
        }

        var selectedCats = EditorCategories.Where(c => c.IsSelected).Select(c => c.Id).ToList();
        var selectedTypes = EditorItemTypes.Where(t => t.IsSelected).Select(t => t.Id).ToList();
        var newCats = string.IsNullOrWhiteSpace(NewCategoryOnFly) ? null : new[] { NewCategoryOnFly.Trim() };
        var newTypes = string.IsNullOrWhiteSpace(NewTypeOnFly) ? null : new[] { NewTypeOnFly.Trim() };

        await using var scope = _scopeFactory.CreateAsyncScope();
        Result<ItemSummaryDto> result;

        if (EditingItemId.HasValue)
        {
            result = await scope.ServiceProvider.GetRequiredService<UpdateItemHandler>().HandleAsync(
                new UpdateItemCommand(
                    EditingItemId.Value, SkuInput, NameInput, UnitInput, DescriptionInput,
                    CanPurchase, CanManufacture, CanSell, salePrice, reorder,
                    selectedCats, newCats, selectedTypes, newTypes),
                CancellationToken.None);
        }
        else
        {
            result = await scope.ServiceProvider.GetRequiredService<CreateItemHandler>().HandleAsync(
                new CreateItemCommand(
                    SkuInput, NameInput, UnitInput, DescriptionInput,
                    CanPurchase, CanManufacture, CanSell, initQty, initCost, salePrice, reorder,
                    selectedCats, newCats, selectedTypes, newTypes),
                CancellationToken.None);
        }

        if (result.IsFailure)
        {
            StatusMessage = _localization.TranslateError(result.Error);
            return;
        }

        NewCategoryOnFly = string.Empty;
        NewTypeOnFly = string.Empty;
        StartNewItem();
        StatusMessage = _localization.GetString("Common.SavedSuccess", "Saved.");
        await CategoriesManager.LoadAsync();
        await TypesManager.LoadAsync();
        await RefreshTagPickersAsync();
        await RefreshItemsAsync();
    }

    [RelayCommand]
    private void EditItem(ItemRowModel? row)
    {
        if (row is null) return;
        var item = row.Source;
        EditingItemId = item.Id;
        SkuInput = item.Sku;
        NameInput = item.Name;
        UnitInput = item.Unit;
        DescriptionInput = item.Description ?? string.Empty;
        CanPurchase = item.CanPurchase;
        CanManufacture = item.CanManufacture;
        CanSell = item.CanSell;
        InitialQtyText = item.QuantityOnHand.ToString("0.####", CultureInfo.InvariantCulture);
        InitialCostText = item.AvgUnitCost.ToString("0.00", CultureInfo.InvariantCulture);
        SalePriceText = item.DefaultSalePrice.ToString("0.00", CultureInfo.InvariantCulture);
        ReorderLevelText = item.ReorderLevel.ToString("0.####", CultureInfo.InvariantCulture);

        var catSet = item.Categories.Select(c => c.Id).ToHashSet();
        foreach (var tag in EditorCategories) tag.IsSelected = catSet.Contains(tag.Id);

        var typeSet = item.ItemTypes.Select(t => t.Id).ToHashSet();
        foreach (var tag in EditorItemTypes) tag.IsSelected = typeSet.Contains(tag.Id);
    }

    [RelayCommand]
    private void StartNewItem()
    {
        EditingItemId = null;
        SkuInput = string.Empty;
        NameInput = string.Empty;
        UnitInput = "pcs";
        DescriptionInput = string.Empty;
        CanPurchase = true;
        CanManufacture = false;
        CanSell = true;
        InitialQtyText = "0";
        InitialCostText = "0";
        SalePriceText = "0";
        ReorderLevelText = "0";
        foreach (var tag in EditorCategories) tag.IsSelected = false;
        foreach (var tag in EditorItemTypes) tag.IsSelected = false;
    }

    [RelayCommand]
    private async Task ToggleItemActiveAsync(ItemRowModel? row)
    {
        if (row is null) return;
        await using var scope = _scopeFactory.CreateAsyncScope();
        var result = await scope.ServiceProvider.GetRequiredService<ArchiveItemHandler>()
            .HandleAsync(new ArchiveItemCommand(row.Id, !row.IsActive), CancellationToken.None);

        if (result.IsFailure)
        {
            StatusMessage = _localization.TranslateError(result.Error);
            return;
        }

        await RefreshItemsAsync();
    }

    [RelayCommand]
    private async Task LoadMovementsAsync(ItemRowModel? row)
    {
        if (row is null) return;
        SelectedItemNameForHistory = $"{row.Sku} — {row.Name}";

        await using var scope = _scopeFactory.CreateAsyncScope();
        var result = await scope.ServiceProvider.GetRequiredService<GetItemStockMovementsHandler>()
            .HandleAsync(new GetItemStockMovementsQuery(row.Id), CancellationToken.None);

        if (result.IsFailure)
        {
            StatusMessage = _localization.TranslateError(result.Error);
            return;
        }

        StockMovements.Clear();
        foreach (var movement in result.Value)
        {
            StockMovements.Add(movement);
        }
    }

    private async Task RefreshTagPickersAsync() => await RefreshTagPickersAsync(null, null);

    private async Task RefreshTagPickersAsync(HashSet<Guid>? overrideEditorCats, HashSet<Guid>? overrideEditorTypes)
    {
        var filterCatSelection = FilterCategories.Where(c => c.IsSelected).Select(c => c.Id).ToHashSet();
        var filterTypeSelection = FilterItemTypes.Where(t => t.IsSelected).Select(t => t.Id).ToHashSet();
        var editorCatSelection = overrideEditorCats ?? EditorCategories.Where(c => c.IsSelected).Select(c => c.Id).ToHashSet();
        var editorTypeSelection = overrideEditorTypes ?? EditorItemTypes.Where(t => t.IsSelected).Select(t => t.Id).ToHashSet();

        await using var scope = _scopeFactory.CreateAsyncScope();
        var catList = await scope.ServiceProvider.GetRequiredService<ListCategoriesHandler>()
            .HandleAsync(new ListCategoriesQuery(IncludeInactive: false), CancellationToken.None);
        var typeList = await scope.ServiceProvider.GetRequiredService<ListItemTypesHandler>()
            .HandleAsync(new ListItemTypesQuery(IncludeInactive: false), CancellationToken.None);

        if (catList.IsSuccess)
        {
            SyncTags(FilterCategories, catList.Value, filterCatSelection);
            SyncTags(EditorCategories, catList.Value, editorCatSelection);
        }

        if (typeList.IsSuccess)
        {
            SyncTags(FilterItemTypes, typeList.Value, filterTypeSelection);
            SyncTags(EditorItemTypes, typeList.Value, editorTypeSelection);
        }
    }

    private static void SyncTags(
        ObservableCollection<SelectableTagItem> target,
        IReadOnlyList<CatalogTagDto> source,
        HashSet<Guid> selectedIds)
    {
        target.Clear();
        foreach (var tag in source)
        {
            target.Add(new SelectableTagItem(tag.Id, tag.Name, selectedIds.Contains(tag.Id)));
        }
    }

    private static bool TryParseDecimal(string raw, out decimal value)
        => decimal.TryParse(raw, NumberStyles.Number, CultureInfo.InvariantCulture, out value);
}
