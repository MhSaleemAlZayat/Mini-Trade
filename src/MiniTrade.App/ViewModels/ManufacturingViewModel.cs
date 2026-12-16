using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.DependencyInjection;
using MiniTrade.App.Services;
using MiniTrade.Application.DTOs;
using MiniTrade.Application.Features.Items;
using MiniTrade.Application.Features.Manufacturing;

namespace MiniTrade.App.ViewModels;

public sealed record BuildComponentRow(
    Guid ComponentItemId,
    string Sku,
    string Name,
    string Unit,
    decimal QuantityUsed,
    decimal AvailableStock,
    decimal AvgUnitCost,
    decimal LineCost)
{
    public bool IsShort => AvailableStock < QuantityUsed;
}

public sealed partial class ManufacturingViewModel : ObservableObject
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILocalizationService _localization;
    private readonly IDialogService _dialogs;
    private bool _isApplyingRecipe;

    // Tab 1: Build / Assemble
    [ObservableProperty] private ItemSummaryDto? _selectedOutputItem;
    [ObservableProperty] private BomRecipeDto? _selectedRecipeForBuild;
    [ObservableProperty] private string _outputQuantityText = "1";
    [ObservableProperty] private string _laborCostText = "0";
    [ObservableProperty] private DateTime? _producedDate = DateTime.Today;
    [ObservableProperty] private string _notesInput = string.Empty;
    [ObservableProperty] private ItemSummaryDto? _selectedComponentItem;
    [ObservableProperty] private string _componentQtyText = "1";

    [ObservableProperty] private decimal _componentsCost;
    [ObservableProperty] private decimal _totalBatchCost;
    [ObservableProperty] private decimal _projectedUnitCost;
    [ObservableProperty] private string? _buildStatusMessage;

    // Inline Build Validation Errors
    [ObservableProperty] private string? _outputItemError;
    [ObservableProperty] private string? _outputQtyError;
    [ObservableProperty] private string? _laborCostError;
    [ObservableProperty] private string? _producedDateError;
    [ObservableProperty] private string? _componentLineError;
    [ObservableProperty] private string? _componentsError;

    // Tab 2: BOM Recipes
    [ObservableProperty] private Guid? _editingRecipeId;
    [ObservableProperty] private string _recipeNameInput = string.Empty;
    [ObservableProperty] private ItemSummaryDto? _recipeOutputItem;
    [ObservableProperty] private string _recipeDefaultQtyText = "1";
    [ObservableProperty] private string _recipeDefaultLaborText = "0";
    [ObservableProperty] private ItemSummaryDto? _recipeComponentItem;
    [ObservableProperty] private string _recipeComponentQtyText = "1";
    [ObservableProperty] private string? _recipeNameError;
    [ObservableProperty] private string? _recipeOutputError;
    [ObservableProperty] private string? _recipeLinesError;
    [ObservableProperty] private string? _recipeStatusMessage;

    // Tab 3: History
    [ObservableProperty] private ProductionOrderDto? _selectedOrder;

    public ManufacturingViewModel(
        IServiceScopeFactory scopeFactory,
        ILocalizationService localization,
        IDialogService dialogs)
    {
        _scopeFactory = scopeFactory;
        _localization = localization;
        _dialogs = dialogs;
    }

    public ObservableCollection<ItemSummaryDto> ManufacturableItems { get; } = [];
    public ObservableCollection<ItemSummaryDto> AllActiveItems { get; } = [];
    public ObservableCollection<BomRecipeDto> Recipes { get; } = [];
    public ObservableCollection<BuildComponentRow> BuildComponents { get; } = [];
    public ObservableCollection<BuildComponentRow> RecipeDraftLines { get; } = [];
    public ObservableCollection<ProductionOrderDto> ProductionHistory { get; } = [];

    public bool HasShortStock => BuildComponents.Any(c => c.IsShort);
    public bool CanExecuteBuild => BuildComponents.Count > 0 && !HasShortStock;

    partial void OnSelectedOutputItemChanged(ItemSummaryDto? value)
    {
        OutputItemError = null;
        if (!_isApplyingRecipe && SelectedRecipeForBuild is not null && value?.Id != SelectedRecipeForBuild.OutputItemId)
        {
            SelectedRecipeForBuild = null;
        }
    }

    partial void OnProducedDateChanged(DateTime? value) => ProducedDateError = null;
    partial void OnSelectedComponentItemChanged(ItemSummaryDto? value) => ComponentLineError = null;
    partial void OnComponentQtyTextChanged(string value) => ComponentLineError = null;
    partial void OnRecipeNameInputChanged(string value) => RecipeNameError = null;
    partial void OnRecipeOutputItemChanged(ItemSummaryDto? value) => RecipeOutputError = null;

    partial void OnOutputQuantityTextChanged(string value)
    {
        OutputQtyError = null;
        if (!_isApplyingRecipe &&
            SelectedRecipeForBuild is not null &&
            SelectedRecipeForBuild.DefaultOutputQuantity > 0m &&
            TryParseDecimal(value, out var newOutputQty) &&
            newOutputQty > 0m)
        {
            ApplyRecipeScaling(SelectedRecipeForBuild, newOutputQty);
        }

        RecalculateBuildCosts();
    }

    partial void OnLaborCostTextChanged(string value)
    {
        LaborCostError = null;
        RecalculateBuildCosts();
    }

    partial void OnSelectedRecipeForBuildChanged(BomRecipeDto? value)
    {
        if (value is null) return;

        _isApplyingRecipe = true;
        try
        {
            SelectedOutputItem = ManufacturableItems.FirstOrDefault(i => i.Id == value.OutputItemId);
            OutputQuantityText = value.DefaultOutputQuantity.ToString("0.####", CultureInfo.InvariantCulture);
            ApplyRecipeScaling(value, value.DefaultOutputQuantity);
            ComponentsError = null;
        }
        finally
        {
            _isApplyingRecipe = false;
        }

        RecalculateBuildCosts();
    }

    private void ApplyRecipeScaling(BomRecipeDto recipe, decimal targetOutputQty)
    {
        var baseQty = recipe.DefaultOutputQuantity > 0m ? recipe.DefaultOutputQuantity : 1m;
        var scale = targetOutputQty / baseQty;

        var previousFlag = _isApplyingRecipe;
        _isApplyingRecipe = true;
        try
        {
            var scaledLabor = Math.Round(recipe.DefaultLaborCost * scale, 2, MidpointRounding.AwayFromZero);
            LaborCostText = scaledLabor.ToString("0.00", CultureInfo.InvariantCulture);

            BuildComponents.Clear();
            foreach (var line in recipe.Lines)
            {
                var latest = AllActiveItems.FirstOrDefault(i => i.Id == line.ComponentItemId);
                var avail = latest?.QuantityOnHand ?? line.CurrentStock;
                var cost = latest?.AvgUnitCost ?? line.AvgUnitCost;
                var scaledQty = Math.Round(line.QuantityRequired * scale, 4, MidpointRounding.AwayFromZero);
                var lineCost = Math.Round(scaledQty * cost, 2, MidpointRounding.AwayFromZero);

                BuildComponents.Add(new BuildComponentRow(
                    line.ComponentItemId,
                    line.ComponentSku,
                    line.ComponentName,
                    line.Unit,
                    scaledQty,
                    avail,
                    cost,
                    lineCost));
            }
        }
        finally
        {
            _isApplyingRecipe = previousFlag;
        }
    }

    public async Task InitializeAsync()
    {
        await ReloadCatalogAsync();
        await RefreshRecipesAsync();
        await RefreshHistoryAsync();
    }

    private async Task ReloadCatalogAsync()
    {
        await using var scope = _scopeFactory.CreateAsyncScope();
        var listHandler = scope.ServiceProvider.GetRequiredService<ListItemsHandler>();

        var allRes = await listHandler.HandleAsync(new ListItemsQuery(new ItemFilter(IncludeInactive: false)), CancellationToken.None);
        if (allRes.IsSuccess)
        {
            AllActiveItems.Clear();
            ManufacturableItems.Clear();
            foreach (var item in allRes.Value)
            {
                AllActiveItems.Add(item);
                if (item.CanManufacture) ManufacturableItems.Add(item);
            }
        }
    }

    [RelayCommand]
    private void AddBuildComponent()
    {
        ComponentLineError = null;
        ComponentsError = null;

        if (SelectedComponentItem is null)
        {
            ComponentLineError = _localization.GetString("Mfg.Validation.ComponentRequired", "Please select a component.");
            return;
        }

        if (SelectedOutputItem is not null && SelectedComponentItem.Id == SelectedOutputItem.Id)
        {
            ComponentLineError = _localization.GetString("Error.Assembly.SelfConsumptionNotAllowed", "Cannot consume output item.");
            return;
        }

        if (!TryParseDecimal(ComponentQtyText, out var qty) || qty <= 0m)
        {
            ComponentLineError = _localization.GetString("Error.Assembly.InvalidComponentQty", "Quantity must be > 0.");
            return;
        }

        var lineCost = Math.Round(qty * SelectedComponentItem.AvgUnitCost, 2, MidpointRounding.AwayFromZero);
        BuildComponents.Add(new BuildComponentRow(
            SelectedComponentItem.Id,
            SelectedComponentItem.Sku,
            SelectedComponentItem.Name,
            SelectedComponentItem.Unit,
            qty,
            SelectedComponentItem.QuantityOnHand,
            SelectedComponentItem.AvgUnitCost,
            lineCost));

        ComponentQtyText = "1";
        RecalculateBuildCosts();
    }

    [RelayCommand]
    private void RemoveBuildComponent(BuildComponentRow? row)
    {
        if (row is null) return;
        BuildComponents.Remove(row);
        RecalculateBuildCosts();
    }

    [RelayCommand]
    private async Task ExecuteBuildAsync()
    {
        OutputItemError = OutputQtyError = LaborCostError = ProducedDateError = ComponentsError = null;
        BuildStatusMessage = null;

        var valid = true;
        if (SelectedOutputItem is null)
        {
            OutputItemError = _localization.GetString("Mfg.Validation.OutputRequired", "Please select a product.");
            valid = false;
        }

        if (!TryParseDecimal(OutputQuantityText, out var outQty) || outQty <= 0m)
        {
            OutputQtyError = _localization.GetString("Error.Assembly.InvalidOutput", "Output quantity must be > 0.");
            valid = false;
        }

        if (!TryParseDecimal(LaborCostText, out var labor) || labor < 0m)
        {
            LaborCostError = _localization.GetString("Error.Assembly.InvalidOutput", "Labor cost must be >= 0.");
            valid = false;
        }

        DateTimeOffset producedUtc = default;
        if (!ProducedDate.HasValue || ProducedDate.Value.Year < 2000 || ProducedDate.Value.Year > 2100)
        {
            ProducedDateError = _localization.GetString("Pur.Validation.DateRequired", "Select a valid date.");
            valid = false;
        }
        else
        {
            producedUtc = new DateTimeOffset(DateTime.SpecifyKind(ProducedDate.Value.Date, DateTimeKind.Utc), TimeSpan.Zero);
        }

        if (BuildComponents.Count == 0)
        {
            ComponentsError = _localization.GetString("Error.Assembly.ComponentsRequired", "Add at least one component.");
            valid = false;
        }
        else if (HasShortStock)
        {
            UpdateShortStockMessage();
            valid = false;
        }

        if (!valid) return;

        var inputs = BuildComponents.Select(c => new ProductionComponentInputDto(c.ComponentItemId, c.QuantityUsed)).ToList();

        await using var scope = _scopeFactory.CreateAsyncScope();
        var result = await scope.ServiceProvider.GetRequiredService<ExecuteProductionOrderHandler>().HandleAsync(
            new ExecuteProductionOrderCommand(
                SelectedOutputItem!.Id,
                outQty,
                labor,
                producedUtc,
                SelectedRecipeForBuild?.Id,
                NotesInput,
                inputs),
            CancellationToken.None);

        if (result.IsFailure)
        {
            BuildStatusMessage = _localization.TranslateError(result.Error);
            return;
        }

        BuildComponents.Clear();
        SelectedRecipeForBuild = null;
        NotesInput = string.Empty;
        LaborCostText = "0";
        OutputQuantityText = "1";
        RecalculateBuildCosts();

        SelectedOrder = result.Value;
        BuildStatusMessage = $"{_localization.GetString("Mfg.BuildSuccess", "Build completed.")} ({result.Value.OrderNumber})";
        await ReloadCatalogAsync();
        await RefreshRecipesAsync();
        await RefreshHistoryAsync();
    }

    [RelayCommand]
    private void AddRecipeLine()
    {
        RecipeLinesError = null;
        if (RecipeComponentItem is null || !TryParseDecimal(RecipeComponentQtyText, out var qty) || qty <= 0m)
        {
            RecipeLinesError = _localization.GetString("Error.Assembly.InvalidComponentQty", "Select a component and quantity > 0.");
            return;
        }

        RecipeDraftLines.Add(new BuildComponentRow(
            RecipeComponentItem.Id,
            RecipeComponentItem.Sku,
            RecipeComponentItem.Name,
            RecipeComponentItem.Unit,
            qty,
            RecipeComponentItem.QuantityOnHand,
            RecipeComponentItem.AvgUnitCost,
            Math.Round(qty * RecipeComponentItem.AvgUnitCost, 2)));

        RecipeComponentQtyText = "1";
    }

    [RelayCommand]
    private void RemoveRecipeLine(BuildComponentRow? row)
    {
        if (row is not null) RecipeDraftLines.Remove(row);
    }

    [RelayCommand]
    private async Task SaveRecipeAsync()
    {
        RecipeNameError = RecipeOutputError = RecipeLinesError = null;
        RecipeStatusMessage = null;

        var valid = true;
        if (string.IsNullOrWhiteSpace(RecipeNameInput))
        {
            RecipeNameError = _localization.GetString("Error.Assembly.RecipeNameInvalid", "Recipe name is required.");
            valid = false;
        }

        if (RecipeOutputItem is null)
        {
            RecipeOutputError = _localization.GetString("Mfg.Validation.OutputRequired", "Select a product.");
            valid = false;
        }

        var qtyOk = TryParseDecimal(RecipeDefaultQtyText, out var defQty) && defQty > 0m;
        var laborOk = TryParseDecimal(RecipeDefaultLaborText, out var defLabor) && defLabor >= 0m;
        if (!qtyOk || !laborOk)
        {
            RecipeOutputError = _localization.GetString("Error.Assembly.InvalidOutput", "Invalid output qty or labor cost.");
            valid = false;
        }

        if (RecipeDraftLines.Count == 0)
        {
            RecipeLinesError = _localization.GetString("Error.Assembly.ComponentsRequired", "Add at least one component.");
            valid = false;
        }

        if (!valid) return;

        var lines = RecipeDraftLines.Select(l => new BomLineInputDto(l.ComponentItemId, l.QuantityUsed)).ToList();

        await using var scope = _scopeFactory.CreateAsyncScope();
        if (EditingRecipeId.HasValue)
        {
            var res = await scope.ServiceProvider.GetRequiredService<UpdateBomRecipeHandler>().HandleAsync(
                new UpdateBomRecipeCommand(EditingRecipeId.Value, RecipeNameInput, RecipeOutputItem!.Id, defQty, defLabor, lines),
                CancellationToken.None);
            if (res.IsFailure)
            {
                RecipeStatusMessage = _localization.TranslateError(res.Error);
                return;
            }
        }
        else
        {
            var res = await scope.ServiceProvider.GetRequiredService<CreateBomRecipeHandler>().HandleAsync(
                new CreateBomRecipeCommand(RecipeNameInput, RecipeOutputItem!.Id, defQty, defLabor, lines),
                CancellationToken.None);
            if (res.IsFailure)
            {
                RecipeStatusMessage = _localization.TranslateError(res.Error);
                return;
            }
        }

        ClearRecipeEditor();
        RecipeStatusMessage = _localization.GetString("Common.SavedSuccess", "Saved.");
        await RefreshRecipesAsync();
    }

    [RelayCommand]
    private void EditRecipe(BomRecipeDto? recipe)
    {
        if (recipe is null) return;
        EditingRecipeId = recipe.Id;
        RecipeNameInput = recipe.Name;
        RecipeOutputItem = ManufacturableItems.FirstOrDefault(i => i.Id == recipe.OutputItemId);
        RecipeDefaultQtyText = recipe.DefaultOutputQuantity.ToString("0.####", CultureInfo.InvariantCulture);
        RecipeDefaultLaborText = recipe.DefaultLaborCost.ToString("0.00", CultureInfo.InvariantCulture);
        RecipeDraftLines.Clear();
        foreach (var l in recipe.Lines)
        {
            RecipeDraftLines.Add(new BuildComponentRow(
                l.ComponentItemId, l.ComponentSku, l.ComponentName, l.Unit,
                l.QuantityRequired, l.CurrentStock, l.AvgUnitCost, Math.Round(l.QuantityRequired * l.AvgUnitCost, 2)));
        }
    }

    [RelayCommand]
    private void ClearRecipeEditor()
    {
        EditingRecipeId = null;
        RecipeNameInput = string.Empty;
        RecipeOutputItem = null;
        RecipeDefaultQtyText = "1";
        RecipeDefaultLaborText = "0";
        RecipeDraftLines.Clear();
    }

    [RelayCommand]
    private async Task DeleteRecipeAsync(BomRecipeDto? recipe)
    {
        if (recipe is null) return;

        var msg = string.Format(
            _localization.GetString("Common.ConfirmDeleteMessage", "Are you sure you want to permanently delete '{0}'?"),
            recipe.Name);
        var title = _localization.GetString("Common.ConfirmDeleteTitle", "Confirm Deletion");
        if (!_dialogs.Confirm(msg, title)) return;

        await using var scope = _scopeFactory.CreateAsyncScope();
        var res = await scope.ServiceProvider.GetRequiredService<DeleteBomRecipeHandler>()
            .HandleAsync(new DeleteBomRecipeCommand(recipe.Id), CancellationToken.None);

        if (res.IsFailure)
        {
            RecipeStatusMessage = _localization.TranslateError(res.Error);
            return;
        }

        if (EditingRecipeId == recipe.Id) ClearRecipeEditor();
        await RefreshRecipesAsync();
    }

    [RelayCommand]
    public async Task RefreshRecipesAsync()
    {
        await using var scope = _scopeFactory.CreateAsyncScope();
        var res = await scope.ServiceProvider.GetRequiredService<ListBomRecipesHandler>()
            .HandleAsync(new ListBomRecipesQuery(IncludeInactive: false), CancellationToken.None);
        if (res.IsSuccess)
        {
            Recipes.Clear();
            foreach (var r in res.Value) Recipes.Add(r);
        }
    }

    [RelayCommand]
    public async Task RefreshHistoryAsync()
    {
        await using var scope = _scopeFactory.CreateAsyncScope();
        var res = await scope.ServiceProvider.GetRequiredService<ListProductionOrdersHandler>()
            .HandleAsync(new ListProductionOrdersQuery(), CancellationToken.None);
        if (res.IsSuccess)
        {
            ProductionHistory.Clear();
            foreach (var o in res.Value) ProductionHistory.Add(o);
        }
    }

    [RelayCommand]
    private void SelectOrder(ProductionOrderDto? order) => SelectedOrder = order;

    private void RecalculateBuildCosts()
    {
        ComponentsCost = BuildComponents.Sum(c => c.LineCost);
        var labor = TryParseDecimal(LaborCostText, out var l) && l >= 0m ? l : 0m;
        TotalBatchCost = ComponentsCost + labor;
        var outQty = TryParseDecimal(OutputQuantityText, out var q) && q > 0m ? q : 1m;
        ProjectedUnitCost = Math.Round(TotalBatchCost / outQty, 2, MidpointRounding.AwayFromZero);

        OnPropertyChanged(nameof(HasShortStock));
        OnPropertyChanged(nameof(CanExecuteBuild));
        UpdateShortStockMessage();
    }

    private void UpdateShortStockMessage()
    {
        var shortRows = BuildComponents.Where(c => c.IsShort).ToList();
        if (shortRows.Count > 0)
        {
            var prefix = _localization.GetString("Error.Inventory.InsufficientStock", "Insufficient stock available for this operation.");
            var details = string.Join(", ", shortRows.Select(c => $"{c.Name} ({c.AvailableStock}/{c.QuantityUsed})"));
            ComponentsError = $"{prefix} {details}";
        }
        else if (ComponentsError is not null)
        {
            ComponentsError = null;
        }
    }

    private static bool TryParseDecimal(string raw, out decimal value)
        => decimal.TryParse(raw, NumberStyles.Number, CultureInfo.InvariantCulture, out value);
}
