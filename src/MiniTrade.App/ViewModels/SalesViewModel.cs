using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.DependencyInjection;
using MiniTrade.App.Services;
using MiniTrade.Application.DTOs;
using MiniTrade.Application.Features.Contacts;
using MiniTrade.Application.Features.Items;
using MiniTrade.Application.Features.Sales;
using MiniTrade.Application.Features.Settings;
using MiniTrade.Domain.Common;
using MiniTrade.Domain.Enums;
using MiniTrade.Domain.ValueObjects;

namespace MiniTrade.App.ViewModels;

public sealed record SalesDraftLine(
    Guid ItemId,
    string ItemSku,
    string ItemName,
    string Unit,
    decimal Quantity,
    decimal UnitPrice,
    decimal UnitCostAtSale,
    decimal LineNetTotal,
    decimal LineTaxAmount,
    decimal LineGrossTotal,
    decimal LineCogs);

public sealed partial class SalesViewModel : ObservableObject
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILocalizationService _localization;
    private readonly IDialogService _dialogs;

    [ObservableProperty] private ContactSummaryDto? _selectedClient;
    [ObservableProperty] private DateTime? _invoiceDate = DateTime.Today;
    [ObservableProperty] private bool _isTaxEnabled;
    [ObservableProperty] private TaxMode _selectedTaxMode = TaxMode.None;
    [ObservableProperty] private string _taxRateText = "0";
    [ObservableProperty] private string _paidAmountText = "0";
    [ObservableProperty] private string _notesInput = string.Empty;

    [ObservableProperty] private ItemSummaryDto? _selectedItem;
    [ObservableProperty] private string _lineQuantityText = "1";
    [ObservableProperty] private string _lineUnitPriceText = "0";
    [ObservableProperty] private decimal _selectedItemAvailableStock;

    [ObservableProperty] private decimal _subtotal;
    [ObservableProperty] private decimal _taxAmount;
    [ObservableProperty] private decimal _grandTotal;
    [ObservableProperty] private decimal _remainingDue;
    [ObservableProperty] private decimal _estimatedCogs;
    [ObservableProperty] private decimal _estimatedGrossProfit;
    [ObservableProperty] private string? _statusMessage;

    // Inline per-field validation errors displayed directly under each input
    [ObservableProperty] private string? _clientError;
    [ObservableProperty] private string? _invoiceDateError;
    [ObservableProperty] private string? _taxRateError;
    [ObservableProperty] private string? _itemLineError;
    [ObservableProperty] private string? _linesError;
    [ObservableProperty] private string? _paidAmountError;

    [ObservableProperty] private SalesDetailDto? _selectedSaleDetail;
    [ObservableProperty] private Guid? _lastPostedSaleId;
    [ObservableProperty] private string? _lastPostedInvoiceNumber;

    public SalesViewModel(
        IServiceScopeFactory scopeFactory,
        ILocalizationService localization,
        IDialogService dialogs)
    {
        _scopeFactory = scopeFactory;
        _localization = localization;
        _dialogs = dialogs;
    }

    public IReadOnlyList<TaxMode> AvailableTaxModes { get; } = [TaxMode.None, TaxMode.Exclusive, TaxMode.Inclusive];
    public ObservableCollection<ContactSummaryDto> ActiveClients { get; } = [];
    public ObservableCollection<ItemSummaryDto> SellableItems { get; } = [];
    public ObservableCollection<SalesDraftLine> DraftLines { get; } = [];
    public ObservableCollection<SalesSummaryDto> Sales { get; } = [];

    public bool HasLastPostedSale => LastPostedSaleId.HasValue;

    partial void OnLastPostedSaleIdChanged(Guid? value) => OnPropertyChanged(nameof(HasLastPostedSale));
    partial void OnSelectedClientChanged(ContactSummaryDto? value) => ClientError = null;
    partial void OnInvoiceDateChanged(DateTime? value) => InvoiceDateError = null;
    partial void OnLineQuantityTextChanged(string value) => ItemLineError = null;
    partial void OnLineUnitPriceTextChanged(string value) => ItemLineError = null;

    partial void OnSelectedTaxModeChanged(TaxMode value)
    {
        TaxRateError = null;
        if (value == TaxMode.None)
        {
            TaxRateText = "0";
        }
        RecalculateDraftLines();
    }

    partial void OnTaxRateTextChanged(string value)
    {
        TaxRateError = null;
        RecalculateDraftLines();
    }

    partial void OnPaidAmountTextChanged(string value)
    {
        PaidAmountError = null;
        RecalculateTotalsOnly();
    }

    partial void OnSelectedItemChanged(ItemSummaryDto? value)
    {
        ItemLineError = null;
        if (value is not null)
        {
            LineUnitPriceText = value.DefaultSalePrice.ToString("0.00", CultureInfo.InvariantCulture);
            SelectedItemAvailableStock = value.QuantityOnHand;
        }
        else
        {
            SelectedItemAvailableStock = 0m;
        }
    }

    public async Task InitializeAsync()
    {
        await using var scope = _scopeFactory.CreateAsyncScope();

        var settingsRes = await scope.ServiceProvider.GetRequiredService<GetAppSettingsHandler>()
            .HandleAsync(new GetAppSettingsQuery(), CancellationToken.None);
        if (settingsRes.IsSuccess)
        {
            IsTaxEnabled = settingsRes.Value.TaxEnabled;
            SelectedTaxMode = IsTaxEnabled ? TaxMode.Exclusive : TaxMode.None;
            TaxRateText = IsTaxEnabled
                ? settingsRes.Value.DefaultTaxRatePercent.ToString("0.##", CultureInfo.InvariantCulture)
                : "0";
        }

        // Active-only clients & sellable items (disabled clients never appear here)
        var clientsRes = await scope.ServiceProvider.GetRequiredService<ListClientsHandler>()
            .HandleAsync(new ListClientsQuery(IncludeInactive: false), CancellationToken.None);
        if (clientsRes.IsSuccess)
        {
            ActiveClients.Clear();
            foreach (var client in clientsRes.Value) ActiveClients.Add(client);
        }

        await RefreshSellableItemsAsync(scope.ServiceProvider);
        await RefreshHistoryAsync();
    }

    private async Task RefreshSellableItemsAsync(IServiceProvider sp)
    {
        var itemsRes = await sp.GetRequiredService<ListItemsHandler>()
            .HandleAsync(new ListItemsQuery(new ItemFilter(CanSell: true, IncludeInactive: false)), CancellationToken.None);
        if (itemsRes.IsSuccess)
        {
            var prevId = SelectedItem?.Id;
            SellableItems.Clear();
            foreach (var item in itemsRes.Value) SellableItems.Add(item);
            if (prevId.HasValue)
            {
                SelectedItem = SellableItems.FirstOrDefault(i => i.Id == prevId.Value);
            }
        }
    }

    [RelayCommand]
    private void AddLine()
    {
        ItemLineError = null;
        LinesError = null;
        StatusMessage = null;

        if (SelectedItem is null)
        {
            ItemLineError = _localization.GetString("Pur.Validation.ItemRequired", "Please select an item.");
            return;
        }

        if (!TryParseDecimal(LineQuantityText, out var qty) || qty <= 0m ||
            !TryParseDecimal(LineUnitPriceText, out var price) || price < 0m)
        {
            ItemLineError = _localization.GetString("Error.Sales.InvalidLine", "Quantity must be > 0 and price >= 0.");
            return;
        }

        var alreadyDraftedQty = DraftLines.Where(l => l.ItemId == SelectedItem.Id).Sum(l => l.Quantity);
        if (alreadyDraftedQty + qty > SelectedItem.QuantityOnHand)
        {
            ItemLineError = string.Format(
                CultureInfo.CurrentCulture,
                _localization.GetString("Sal.Validation.InsufficientStock", "Requested quantity ({0}) exceeds available stock ({1})."),
                alreadyDraftedQty + qty,
                SelectedItem.QuantityOnHand);
            return;
        }

        var (mode, rate) = GetEffectiveTax();
        var calc = TaxCalculator.CalculateLine(qty, Money.FromDecimal(price), mode, rate);
        var lineCogs = Money.FromDecimal(qty * SelectedItem.AvgUnitCost).ToDecimal();

        DraftLines.Add(new SalesDraftLine(
            SelectedItem.Id,
            SelectedItem.Sku,
            SelectedItem.Name,
            SelectedItem.Unit,
            qty,
            price,
            SelectedItem.AvgUnitCost,
            calc.NetTotal.ToDecimal(),
            calc.TaxAmount.ToDecimal(),
            calc.GrossTotal.ToDecimal(),
            lineCogs));

        LineQuantityText = "1";
        RecalculateTotalsOnly();
    }

    [RelayCommand]
    private void RemoveLine(SalesDraftLine? line)
    {
        if (line is null) return;
        DraftLines.Remove(line);
        LinesError = null;
        RecalculateTotalsOnly();
    }

    [RelayCommand]
    private void PayFull()
    {
        PaidAmountError = null;
        PaidAmountText = GrandTotal.ToString("0.00", CultureInfo.InvariantCulture);
    }

    [RelayCommand]
    private async Task PostSaleAsync()
    {
        ClearValidationErrors();
        StatusMessage = null;

        var hasErrors = false;

        if (SelectedClient is null)
        {
            ClientError = _localization.GetString("Sal.Validation.ClientRequired", "Please select a client.");
            hasErrors = true;
        }

        if (!InvoiceDate.HasValue)
        {
            InvoiceDateError = _localization.GetString("Pur.Validation.DateRequired", "Please choose an invoice date.");
            hasErrors = true;
        }

        decimal parsedTaxRate = 0m;
        if (IsTaxEnabled && SelectedTaxMode != TaxMode.None)
        {
            if (!TryParseDecimal(TaxRateText, out parsedTaxRate) || parsedTaxRate < 0m || parsedTaxRate > 100m)
            {
                TaxRateError = _localization.GetString("Pur.Validation.TaxRateInvalid", "Tax rate must be between 0 and 100.");
                hasErrors = true;
            }
        }

        if (DraftLines.Count == 0)
        {
            LinesError = _localization.GetString("Error.Sales.LinesRequired", "Add at least one item line before posting.");
            hasErrors = true;
        }

        if (!TryParseDecimal(PaidAmountText, out var paid) || paid < 0m)
        {
            PaidAmountError = _localization.GetString("Error.Sales.PaidAmountInvalid", "Paid amount must be between 0 and total.");
            hasErrors = true;
        }
        else if (DraftLines.Count > 0 && paid > GrandTotal)
        {
            PaidAmountError = _localization.GetString("Error.Sales.PaidAmountInvalid", "Paid amount must be between 0 and total.");
            hasErrors = true;
        }

        if (hasErrors)
        {
            return;
        }

        var taxMode = IsTaxEnabled ? SelectedTaxMode : TaxMode.None;
        var taxRate = taxMode == TaxMode.None ? 0m : parsedTaxRate;
        var invoiceDateUtc = new DateTimeOffset(DateTime.SpecifyKind(InvoiceDate!.Value.Date, DateTimeKind.Utc), TimeSpan.Zero);

        await using var scope = _scopeFactory.CreateAsyncScope();
        var handler = scope.ServiceProvider.GetRequiredService<CreateSalesInvoiceHandler>();
        var result = await handler.HandleAsync(
            new CreateSalesInvoiceCommand(
                SelectedClient!.Id,
                invoiceDateUtc,
                taxMode,
                taxRate,
                paid,
                NotesInput,
                DraftLines.Select(l => new SalesLineInputDto(l.ItemId, l.Quantity, l.UnitPrice)).ToList()),
            CancellationToken.None);

        if (result.IsFailure)
        {
            ApplyServerError(result.Error);
            return;
        }

        LastPostedSaleId = result.Value.Id;
        LastPostedInvoiceNumber = result.Value.InvoiceNumber;
        SelectedSaleDetail = result.Value;

        DraftLines.Clear();
        PaidAmountText = "0";
        NotesInput = string.Empty;
        RecalculateTotalsOnly();

        StatusMessage = string.Format(
            CultureInfo.CurrentCulture,
            _localization.GetString("Sal.PostedSuccess", "Sale {0} posted successfully."),
            result.Value.InvoiceNumber);

        await RefreshSellableItemsAsync(scope.ServiceProvider);
        await RefreshHistoryAsync();
    }

    [RelayCommand]
    private async Task RefreshHistoryAsync()
    {
        await using var scope = _scopeFactory.CreateAsyncScope();
        var res = await scope.ServiceProvider.GetRequiredService<ListSalesHandler>()
            .HandleAsync(new ListSalesQuery(new SalesFilter()), CancellationToken.None);

        if (res.IsSuccess)
        {
            Sales.Clear();
            foreach (var s in res.Value) Sales.Add(s);
        }
    }

    [RelayCommand]
    private async Task ViewSaleDetailAsync(SalesSummaryDto? summary)
    {
        if (summary is null) return;
        await using var scope = _scopeFactory.CreateAsyncScope();
        var res = await scope.ServiceProvider.GetRequiredService<GetSalesDetailHandler>()
            .HandleAsync(new GetSalesDetailQuery(summary.Id), CancellationToken.None);

        if (res.IsSuccess)
        {
            SelectedSaleDetail = res.Value;
        }
    }

    [RelayCommand]
    private Task ExportLastPostedPdfAsync()
    {
        if (!LastPostedSaleId.HasValue || string.IsNullOrWhiteSpace(LastPostedInvoiceNumber))
        {
            return Task.CompletedTask;
        }

        return ExportPdfCoreAsync(LastPostedSaleId.Value, LastPostedInvoiceNumber);
    }

    [RelayCommand]
    private Task ExportSaleSummaryPdfAsync(SalesSummaryDto? summary)
    {
        if (summary is null) return Task.CompletedTask;
        return ExportPdfCoreAsync(summary.Id, summary.InvoiceNumber);
    }

    [RelayCommand]
    private Task ExportSelectedDetailPdfAsync()
    {
        if (SelectedSaleDetail is null) return Task.CompletedTask;
        return ExportPdfCoreAsync(SelectedSaleDetail.Id, SelectedSaleDetail.InvoiceNumber);
    }

    private async Task ExportPdfCoreAsync(Guid saleId, string invoiceNumber)
    {
        var outputPath = _dialogs.SaveFile(
            defaultFileName: $"{invoiceNumber}.pdf",
            filter: "PDF Document (*.pdf)|*.pdf");

        if (string.IsNullOrWhiteSpace(outputPath))
        {
            return;
        }

        await using var scope = _scopeFactory.CreateAsyncScope();
        var handler = scope.ServiceProvider.GetRequiredService<ExportSalesInvoicePdfHandler>();
        var result = await handler.HandleAsync(
            new ExportSalesInvoicePdfCommand(saleId, outputPath, _localization.CurrentLanguage),
            CancellationToken.None);

        if (result.IsFailure)
        {
            _dialogs.ShowError(_localization.GetString($"Error.{result.Error.Code}", result.Error.Message));
            return;
        }

        StatusMessage = string.Format(
            CultureInfo.CurrentCulture,
            _localization.GetString("Sal.PdfExported", "PDF saved to {0}"),
            result.Value);

        _dialogs.OpenFileInShell(result.Value);
    }

    private void ClearValidationErrors()
    {
        ClientError = null;
        InvoiceDateError = null;
        TaxRateError = null;
        ItemLineError = null;
        LinesError = null;
        PaidAmountError = null;
    }

    private void ApplyServerError(Error error)
    {
        var message = _localization.GetString($"Error.{error.Code}", error.Message);
        switch (error.Code)
        {
            case "Contacts.ClientNotFound":
            case "Contacts.ClientInactive":
                ClientError = message;
                break;
            case "Tax.RateRange":
            case "Tax.RateMustBeZeroWhenNone":
                TaxRateError = message;
                break;
            case "Sales.PaidAmountInvalid":
                PaidAmountError = message;
                break;
            case "Sales.LinesRequired":
            case "Sales.InvalidLine":
            case "Sales.ItemNotSellable":
            case "Inventory.ItemNotFound":
            case "Inventory.InsufficientStock":
                LinesError = message;
                break;
            default:
                StatusMessage = message;
                break;
        }
    }

    private (TaxMode Mode, TaxRate Rate) GetEffectiveTax()
    {
        if (!IsTaxEnabled || SelectedTaxMode == TaxMode.None)
        {
            return (TaxMode.None, TaxRate.Zero);
        }

        var parsed = TryParseDecimal(TaxRateText, out var r) ? Math.Clamp(r, 0m, 100m) : 0m;
        var rate = TaxRate.Create(parsed);
        return (SelectedTaxMode, rate.IsSuccess ? rate.Value : TaxRate.Zero);
    }

    private void RecalculateDraftLines()
    {
        var (mode, rate) = GetEffectiveTax();
        for (var i = 0; i < DraftLines.Count; i++)
        {
            var l = DraftLines[i];
            var calc = TaxCalculator.CalculateLine(l.Quantity, Money.FromDecimal(l.UnitPrice), mode, rate);
            DraftLines[i] = l with
            {
                LineNetTotal = calc.NetTotal.ToDecimal(),
                LineTaxAmount = calc.TaxAmount.ToDecimal(),
                LineGrossTotal = calc.GrossTotal.ToDecimal()
            };
        }

        RecalculateTotalsOnly();
    }

    private void RecalculateTotalsOnly()
    {
        Subtotal = DraftLines.Sum(l => l.LineNetTotal);
        TaxAmount = DraftLines.Sum(l => l.LineTaxAmount);
        GrandTotal = DraftLines.Sum(l => l.LineGrossTotal);
        EstimatedCogs = DraftLines.Sum(l => l.LineCogs);
        EstimatedGrossProfit = Subtotal - EstimatedCogs;
        var paid = TryParseDecimal(PaidAmountText, out var p) && p >= 0m ? p : 0m;
        RemainingDue = Math.Max(0m, GrandTotal - paid);
    }

    private static bool TryParseDecimal(string? text, out decimal value)
    {
        return decimal.TryParse(text, NumberStyles.Number, CultureInfo.InvariantCulture, out value)
            || decimal.TryParse(text, NumberStyles.Number, CultureInfo.CurrentCulture, out value);
    }
}
