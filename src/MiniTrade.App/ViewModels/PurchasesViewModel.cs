using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.DependencyInjection;
using MiniTrade.App.Services;
using MiniTrade.Application.DTOs;
using MiniTrade.Application.Features.Contacts;
using MiniTrade.Application.Features.Items;
using MiniTrade.Application.Features.Purchases;
using MiniTrade.Application.Features.Settings;
using MiniTrade.Domain.Common;
using MiniTrade.Domain.Enums;
using MiniTrade.Domain.ValueObjects;

namespace MiniTrade.App.ViewModels;

public sealed record PurchaseDraftLine(
    Guid ItemId,
    string ItemSku,
    string ItemName,
    string Unit,
    decimal Quantity,
    decimal UnitPrice,
    decimal LineNetTotal,
    decimal LineTaxAmount,
    decimal LineGrossTotal);

public sealed partial class PurchasesViewModel : ObservableObject
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILocalizationService _localization;

    [ObservableProperty] private ContactSummaryDto? _selectedStore;
    [ObservableProperty] private DateTime? _invoiceDate = DateTime.Today;
    [ObservableProperty] private bool _isTaxEnabled;
    [ObservableProperty] private TaxMode _selectedTaxMode = TaxMode.None;
    [ObservableProperty] private string _taxRateText = "0";
    [ObservableProperty] private string _paidAmountText = "0";
    [ObservableProperty] private string _notesInput = string.Empty;

    [ObservableProperty] private ItemSummaryDto? _selectedItem;
    [ObservableProperty] private string _lineQuantityText = "1";
    [ObservableProperty] private string _lineUnitPriceText = "0";

    [ObservableProperty] private decimal _subtotal;
    [ObservableProperty] private decimal _taxAmount;
    [ObservableProperty] private decimal _grandTotal;
    [ObservableProperty] private decimal _remainingDue;
    [ObservableProperty] private string? _statusMessage;

    // Inline per-field validation errors displayed directly under each input
    [ObservableProperty] private string? _storeError;
    [ObservableProperty] private string? _invoiceDateError;
    [ObservableProperty] private string? _taxRateError;
    [ObservableProperty] private string? _itemLineError;
    [ObservableProperty] private string? _linesError;
    [ObservableProperty] private string? _paidAmountError;

    [ObservableProperty] private PurchaseDetailDto? _selectedPurchaseDetail;

    public PurchasesViewModel(IServiceScopeFactory scopeFactory, ILocalizationService localization)
    {
        _scopeFactory = scopeFactory;
        _localization = localization;
    }

    public IReadOnlyList<TaxMode> AvailableTaxModes { get; } = [TaxMode.None, TaxMode.Exclusive, TaxMode.Inclusive];
    public ObservableCollection<ContactSummaryDto> ActiveStores { get; } = [];
    public ObservableCollection<ItemSummaryDto> PurchasableItems { get; } = [];
    public ObservableCollection<PurchaseDraftLine> DraftLines { get; } = [];
    public ObservableCollection<PurchaseSummaryDto> Purchases { get; } = [];

    partial void OnSelectedStoreChanged(ContactSummaryDto? value) => StoreError = null;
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
            LineUnitPriceText = value.AvgUnitCost.ToString("0.00", CultureInfo.InvariantCulture);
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

        // Active-only stores & purchasable items (disabled stores never appear here)
        var storesRes = await scope.ServiceProvider.GetRequiredService<ListStoresHandler>()
            .HandleAsync(new ListStoresQuery(IncludeInactive: false), CancellationToken.None);
        if (storesRes.IsSuccess)
        {
            ActiveStores.Clear();
            foreach (var store in storesRes.Value) ActiveStores.Add(store);
        }

        var itemsRes = await scope.ServiceProvider.GetRequiredService<ListItemsHandler>()
            .HandleAsync(new ListItemsQuery(new ItemFilter(CanPurchase: true, IncludeInactive: false)), CancellationToken.None);
        if (itemsRes.IsSuccess)
        {
            PurchasableItems.Clear();
            foreach (var item in itemsRes.Value) PurchasableItems.Add(item);
        }

        await RefreshHistoryAsync();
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
            ItemLineError = _localization.GetString("Error.Purchase.InvalidLine", "Quantity must be > 0 and unit price >= 0.");
            return;
        }

        var breakdown = CalculateLinePreview(qty, price);
        DraftLines.Add(new PurchaseDraftLine(
            SelectedItem.Id,
            SelectedItem.Sku,
            SelectedItem.Name,
            SelectedItem.Unit,
            qty,
            price,
            breakdown.NetTotal.ToDecimal(),
            breakdown.TaxAmount.ToDecimal(),
            breakdown.GrossTotal.ToDecimal()));

        LineQuantityText = "1";
        RecalculateTotalsOnly();
    }

    [RelayCommand]
    private void RemoveLine(PurchaseDraftLine? line)
    {
        if (line is null) return;
        DraftLines.Remove(line);
        RecalculateTotalsOnly();
    }

    [RelayCommand]
    private void PayFull()
    {
        PaidAmountText = GrandTotal.ToString("0.00", CultureInfo.InvariantCulture);
    }

    [RelayCommand]
    private async Task PostPurchaseAsync()
    {
        ClearValidationErrors();
        StatusMessage = null;

        if (!ValidateBeforePost(out var invoiceDateUtc, out var taxMode, out var taxRate, out var paid))
        {
            return;
        }

        var lines = DraftLines.Select(l => new PurchaseLineInputDto(l.ItemId, l.Quantity, l.UnitPrice)).ToList();

        await using var scope = _scopeFactory.CreateAsyncScope();
        var result = await scope.ServiceProvider.GetRequiredService<CreatePurchaseInvoiceHandler>().HandleAsync(
            new CreatePurchaseInvoiceCommand(
                SelectedStore!.Id,
                invoiceDateUtc,
                taxMode,
                taxRate,
                paid,
                NotesInput,
                lines),
            CancellationToken.None);

        if (result.IsFailure)
        {
            StatusMessage = _localization.TranslateError(result.Error);
            return;
        }

        DraftLines.Clear();
        PaidAmountText = "0";
        NotesInput = string.Empty;
        RecalculateTotalsOnly();
        SelectedPurchaseDetail = result.Value;
        StatusMessage = $"{_localization.GetString("Pur.PostedSuccess", "Posted.")} ({result.Value.InvoiceNumber})";
        await RefreshHistoryAsync();
    }

    private bool ValidateBeforePost(
        out DateTimeOffset invoiceDateUtc,
        out TaxMode effectiveTaxMode,
        out decimal effectiveTaxRate,
        out decimal paidAmount)
    {
        var isValid = true;
        invoiceDateUtc = default;
        effectiveTaxMode = IsTaxEnabled ? SelectedTaxMode : TaxMode.None;
        effectiveTaxRate = 0m;
        paidAmount = 0m;

        if (SelectedStore is null)
        {
            StoreError = _localization.GetString("Pur.Validation.StoreRequired", "Please select a store.");
            isValid = false;
        }

        if (!InvoiceDate.HasValue || InvoiceDate.Value.Year < 2000 || InvoiceDate.Value.Year > 2100)
        {
            InvoiceDateError = _localization.GetString("Pur.Validation.DateRequired", "Please select a valid invoice date.");
            isValid = false;
        }
        else
        {
            var utcDate = DateTime.SpecifyKind(InvoiceDate.Value.Date, DateTimeKind.Utc);
            invoiceDateUtc = new DateTimeOffset(utcDate, TimeSpan.Zero);
        }

        if (effectiveTaxMode != TaxMode.None)
        {
            if (!TryParseDecimal(TaxRateText, out var parsedRate) || parsedRate < 0m || parsedRate > 100m)
            {
                TaxRateError = _localization.GetString("Error.Tax.RateRange", "Tax rate must be between 0 and 100.");
                isValid = false;
            }
            else
            {
                effectiveTaxRate = parsedRate;
            }
        }

        if (DraftLines.Count == 0)
        {
            LinesError = _localization.GetString("Error.Purchase.LinesRequired", "Add at least one item line.");
            isValid = false;
        }

        if (!TryParseDecimal(PaidAmountText, out var parsedPaid) || parsedPaid < 0m || parsedPaid > GrandTotal)
        {
            PaidAmountError = _localization.GetString("Error.Purchase.PaidAmountInvalid", "Paid amount must be between 0 and total.");
            isValid = false;
        }
        else
        {
            paidAmount = parsedPaid;
        }

        return isValid;
    }

    private void ClearValidationErrors()
    {
        StoreError = null;
        InvoiceDateError = null;
        TaxRateError = null;
        ItemLineError = null;
        LinesError = null;
        PaidAmountError = null;
    }

    [RelayCommand]
    public async Task RefreshHistoryAsync()
    {
        await using var scope = _scopeFactory.CreateAsyncScope();
        var result = await scope.ServiceProvider.GetRequiredService<ListPurchasesHandler>()
            .HandleAsync(new ListPurchasesQuery(new PurchaseFilter()), CancellationToken.None);

        if (result.IsFailure)
        {
            StatusMessage = _localization.TranslateError(result.Error);
            return;
        }

        Purchases.Clear();
        foreach (var p in result.Value) Purchases.Add(p);
    }

    [RelayCommand]
    private async Task LoadDetailAsync(PurchaseSummaryDto? summary)
    {
        if (summary is null) return;
        await using var scope = _scopeFactory.CreateAsyncScope();
        var result = await scope.ServiceProvider.GetRequiredService<GetPurchaseDetailHandler>()
            .HandleAsync(new GetPurchaseDetailQuery(summary.Id), CancellationToken.None);

        if (result.IsSuccess)
        {
            SelectedPurchaseDetail = result.Value;
        }
    }

    private void RecalculateDraftLines()
    {
        for (var i = 0; i < DraftLines.Count; i++)
        {
            var line = DraftLines[i];
            var b = CalculateLinePreview(line.Quantity, line.UnitPrice);
            DraftLines[i] = line with
            {
                LineNetTotal = b.NetTotal.ToDecimal(),
                LineTaxAmount = b.TaxAmount.ToDecimal(),
                LineGrossTotal = b.GrossTotal.ToDecimal()
            };
        }

        RecalculateTotalsOnly();
    }

    private void RecalculateTotalsOnly()
    {
        Subtotal = DraftLines.Sum(l => l.LineNetTotal);
        TaxAmount = DraftLines.Sum(l => l.LineTaxAmount);
        GrandTotal = DraftLines.Sum(l => l.LineGrossTotal);
        var paid = TryParseDecimal(PaidAmountText, out var p) && p >= 0m ? p : 0m;
        RemainingDue = Math.Max(0m, GrandTotal - paid);
    }

    private LineTaxBreakdown CalculateLinePreview(decimal qty, decimal unitPrice)
    {
        var mode = IsTaxEnabled ? SelectedTaxMode : TaxMode.None;
        var rateVal = TryParseDecimal(TaxRateText, out var r) && r is >= 0m and <= 100m ? r : 0m;
        var rate = TaxRate.Create(mode == TaxMode.None ? 0m : rateVal).Value;
        return TaxCalculator.CalculateLine(qty, Money.FromDecimal(unitPrice), mode, rate);
    }

    private static bool TryParseDecimal(string raw, out decimal value)
        => decimal.TryParse(raw, NumberStyles.Number, CultureInfo.InvariantCulture, out value);
}
