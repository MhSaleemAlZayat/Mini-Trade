using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Text;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.DependencyInjection;
using MiniTrade.App.Services;
using MiniTrade.Application.DTOs;
using MiniTrade.Application.Features.Items;
using MiniTrade.Application.Features.Reports;

namespace MiniTrade.App.ViewModels;

public sealed partial class ReportsViewModel : ObservableObject
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILocalizationService _localization;
    private readonly IDialogService _dialogs;

    // P&L filters
    [ObservableProperty] private DateTime? _pnlFromDate = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
    [ObservableProperty] private DateTime? _pnlToDate = DateTime.Today;
    [ObservableProperty] private string? _pnlDateError;
    [ObservableProperty] private ProfitAndLossReportDto? _pnlReport;

    // Payables & Receivables
    [ObservableProperty] private bool _includeZeroPayables;
    [ObservableProperty] private decimal _totalPayables;
    [ObservableProperty] private bool _includeZeroReceivables;
    [ObservableProperty] private decimal _totalReceivables;

    // Valuation
    [ObservableProperty] private CatalogTagDto? _selectedCategory;
    [ObservableProperty] private CatalogTagDto? _selectedItemType;
    [ObservableProperty] private bool _lowStockOnly;
    [ObservableProperty] private decimal _totalInventoryValuation;

    // Production History
    [ObservableProperty] private DateTime? _prodFromDate = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
    [ObservableProperty] private DateTime? _prodToDate = DateTime.Today;
    [ObservableProperty] private decimal _totalProductionCost;

    [ObservableProperty] private string? _statusMessage;

    public ReportsViewModel(
        IServiceScopeFactory scopeFactory,
        ILocalizationService localization,
        IDialogService dialogs)
    {
        _scopeFactory = scopeFactory;
        _localization = localization;
        _dialogs = dialogs;
    }

    public ObservableCollection<ContactBalanceRowDto> Payables { get; } = [];
    public ObservableCollection<ContactBalanceRowDto> Receivables { get; } = [];
    public ObservableCollection<InventoryValuationRowDto> ValuationRows { get; } = [];
    public ObservableCollection<CatalogTagDto> Categories { get; } = [];
    public ObservableCollection<CatalogTagDto> ItemTypes { get; } = [];
    public ObservableCollection<ProductionOrderDto> ProductionOrders { get; } = [];

    partial void OnIncludeZeroPayablesChanged(bool value) => _ = RefreshPayablesAsync();
    partial void OnIncludeZeroReceivablesChanged(bool value) => _ = RefreshReceivablesAsync();
    partial void OnSelectedCategoryChanged(CatalogTagDto? value) => _ = RefreshValuationAsync();
    partial void OnSelectedItemTypeChanged(CatalogTagDto? value) => _ = RefreshValuationAsync();
    partial void OnLowStockOnlyChanged(bool value) => _ = RefreshValuationAsync();

    public async Task InitializeAsync()
    {
        await using var scope = _scopeFactory.CreateAsyncScope();

        var cats = await scope.ServiceProvider.GetRequiredService<ListCategoriesHandler>()
            .HandleAsync(new ListCategoriesQuery(IncludeInactive: false), CancellationToken.None);
        if (cats.IsSuccess)
        {
            Categories.Clear();
            foreach (var c in cats.Value) Categories.Add(c);
        }

        var types = await scope.ServiceProvider.GetRequiredService<ListItemTypesHandler>()
            .HandleAsync(new ListItemTypesQuery(IncludeInactive: false), CancellationToken.None);
        if (types.IsSuccess)
        {
            ItemTypes.Clear();
            foreach (var t in types.Value) ItemTypes.Add(t);
        }

        await RefreshPnlAsync();
        await RefreshPayablesAsync();
        await RefreshReceivablesAsync();
        await RefreshValuationAsync();
        await RefreshProductionAsync();
    }

    [RelayCommand]
    private async Task RefreshPnlAsync()
    {
        PnlDateError = null;
        if (!PnlFromDate.HasValue || !PnlToDate.HasValue)
        {
            PnlDateError = _localization.GetString("Error.Reports.InvalidDateRange", "Start date must be on or before end date.");
            return;
        }

        var fromUtc = new DateTimeOffset(DateTime.SpecifyKind(PnlFromDate.Value.Date, DateTimeKind.Utc), TimeSpan.Zero);
        var toUtc = new DateTimeOffset(DateTime.SpecifyKind(PnlToDate.Value.Date.AddDays(1).AddTicks(-1), DateTimeKind.Utc), TimeSpan.Zero);

        await using var scope = _scopeFactory.CreateAsyncScope();
        var res = await scope.ServiceProvider.GetRequiredService<GetProfitAndLossHandler>()
            .HandleAsync(new GetProfitAndLossQuery(fromUtc, toUtc), CancellationToken.None);

        if (res.IsFailure)
        {
            PnlDateError = _localization.GetString($"Error.{res.Error.Code}", res.Error.Message);
            return;
        }

        PnlReport = res.Value;
    }

    [RelayCommand]
    private async Task RefreshPayablesAsync()
    {
        await using var scope = _scopeFactory.CreateAsyncScope();
        var res = await scope.ServiceProvider.GetRequiredService<GetPayablesReportHandler>()
            .HandleAsync(new GetPayablesReportQuery(IncludeZeroPayables), CancellationToken.None);
        if (res.IsSuccess)
        {
            Payables.Clear();
            foreach (var r in res.Value.Stores) Payables.Add(r);
            TotalPayables = res.Value.TotalPayables;
        }
    }

    [RelayCommand]
    private async Task RefreshReceivablesAsync()
    {
        await using var scope = _scopeFactory.CreateAsyncScope();
        var res = await scope.ServiceProvider.GetRequiredService<GetReceivablesReportHandler>()
            .HandleAsync(new GetReceivablesReportQuery(IncludeZeroReceivables), CancellationToken.None);
        if (res.IsSuccess)
        {
            Receivables.Clear();
            foreach (var r in res.Value.Clients) Receivables.Add(r);
            TotalReceivables = res.Value.TotalReceivables;
        }
    }

    [RelayCommand]
    private async Task RefreshValuationAsync()
    {
        await using var scope = _scopeFactory.CreateAsyncScope();
        IReadOnlyList<Guid>? catIds = SelectedCategory is null ? null : [SelectedCategory.Id];
        IReadOnlyList<Guid>? typeIds = SelectedItemType is null ? null : [SelectedItemType.Id];

        var res = await scope.ServiceProvider.GetRequiredService<GetInventoryValuationHandler>()
            .HandleAsync(new GetInventoryValuationQuery(catIds, typeIds, LowStockOnly), CancellationToken.None);
        if (res.IsSuccess)
        {
            ValuationRows.Clear();
            foreach (var row in res.Value.Items) ValuationRows.Add(row);
            TotalInventoryValuation = res.Value.TotalValuation;
        }
    }

    [RelayCommand]
    private void ClearValuationFilters()
    {
        SelectedCategory = null;
        SelectedItemType = null;
        LowStockOnly = false;
    }

    [RelayCommand]
    private async Task RefreshProductionAsync()
    {
        DateTimeOffset? fromUtc = ProdFromDate.HasValue
            ? new DateTimeOffset(DateTime.SpecifyKind(ProdFromDate.Value.Date, DateTimeKind.Utc), TimeSpan.Zero)
            : null;
        DateTimeOffset? toUtc = ProdToDate.HasValue
            ? new DateTimeOffset(DateTime.SpecifyKind(ProdToDate.Value.Date.AddDays(1).AddTicks(-1), DateTimeKind.Utc), TimeSpan.Zero)
            : null;

        await using var scope = _scopeFactory.CreateAsyncScope();
        var res = await scope.ServiceProvider.GetRequiredService<GetProductionHistoryHandler>()
            .HandleAsync(new GetProductionHistoryQuery(fromUtc, toUtc), CancellationToken.None);
        if (res.IsSuccess)
        {
            ProductionOrders.Clear();
            foreach (var o in res.Value.Orders) ProductionOrders.Add(o);
            TotalProductionCost = res.Value.TotalProductionCost;
        }
    }

    [RelayCommand]
    private void ExportPayablesCsv()
    {
        ExportCsv("stores-payables.csv", sb =>
        {
            sb.AppendLine("Store,Phone,TotalPurchased,TotalPaid,OutstandingPayable,UnpaidInvoices");
            foreach (var r in Payables)
            {
                sb.AppendLine($"{Csv(r.ContactName)},{Csv(r.Phone)},{r.TotalVolume:0.00},{r.TotalSettled:0.00},{r.OutstandingBalance:0.00},{r.UnpaidInvoiceCount}");
            }
        });
    }

    [RelayCommand]
    private void ExportReceivablesCsv()
    {
        ExportCsv("clients-receivables.csv", sb =>
        {
            sb.AppendLine("Client,Phone,TotalSold,TotalCollected,OutstandingReceivable,UnpaidInvoices");
            foreach (var r in Receivables)
            {
                sb.AppendLine($"{Csv(r.ContactName)},{Csv(r.Phone)},{r.TotalVolume:0.00},{r.TotalSettled:0.00},{r.OutstandingBalance:0.00},{r.UnpaidInvoiceCount}");
            }
        });
    }

    [RelayCommand]
    private void ExportValuationCsv()
    {
        ExportCsv("inventory-valuation.csv", sb =>
        {
            sb.AppendLine("SKU,Name,Unit,Categories,Types,QtyOnHand,AvgUnitCost,TotalValue,ReorderLevel");
            foreach (var r in ValuationRows)
            {
                sb.AppendLine($"{Csv(r.Sku)},{Csv(r.Name)},{Csv(r.Unit)},{Csv(r.CategoriesDisplay)},{Csv(r.TypesDisplay)},{r.QuantityOnHand},{r.AvgUnitCost:0.00},{r.TotalStockValue:0.00},{r.ReorderLevel}");
            }
        });
    }

    private void ExportCsv(string defaultFileName, Action<StringBuilder> writeBody)
    {
        var path = _dialogs.SaveFile(defaultFileName, "CSV File (*.csv)|*.csv");
        if (string.IsNullOrWhiteSpace(path)) return;

        var sb = new StringBuilder();
        writeBody(sb);
        File.WriteAllText(path, sb.ToString(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
        StatusMessage = string.Format(
            CultureInfo.CurrentCulture,
            _localization.GetString("Rep.CsvExported", "Report exported to {0}"),
            path);
        _dialogs.OpenFileInShell(path);
    }

    private static string Csv(string? value)
    {
        if (string.IsNullOrEmpty(value)) return string.Empty;
        return $"\"{value.Replace("\"", "\"\"")}\"";
    }
}
