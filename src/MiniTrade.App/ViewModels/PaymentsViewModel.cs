using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.DependencyInjection;
using MiniTrade.App.Services;
using MiniTrade.Application.DTOs;
using MiniTrade.Application.Features.Contacts;
using MiniTrade.Application.Features.Payments;
using MiniTrade.Application.Features.Purchases;
using MiniTrade.Application.Features.Sales;
using MiniTrade.Domain.Common;
using MiniTrade.Domain.Enums;

namespace MiniTrade.App.ViewModels;

public sealed partial class PaymentsViewModel : ObservableObject
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILocalizationService _localization;

    // Pay Store tab
    [ObservableProperty] private ContactSummaryDto? _selectedStore;
    [ObservableProperty] private PurchaseSummaryDto? _selectedStoreInvoice;
    [ObservableProperty] private string _storeAmountText = "0";
    [ObservableProperty] private PaymentMethod _storeMethod = PaymentMethod.Cash;
    [ObservableProperty] private DateTime? _storePaidDate = DateTime.Today;
    [ObservableProperty] private string _storeReference = string.Empty;
    [ObservableProperty] private string _storeNotes = string.Empty;
    [ObservableProperty] private string? _storeSelectError;
    [ObservableProperty] private string? _storeAmountError;
    [ObservableProperty] private string? _storeDateError;
    [ObservableProperty] private string? _storeStatusMessage;

    // Receive Client tab
    [ObservableProperty] private ContactSummaryDto? _selectedClient;
    [ObservableProperty] private SalesSummaryDto? _selectedClientInvoice;
    [ObservableProperty] private string _clientAmountText = "0";
    [ObservableProperty] private PaymentMethod _clientMethod = PaymentMethod.Cash;
    [ObservableProperty] private DateTime? _clientPaidDate = DateTime.Today;
    [ObservableProperty] private string _clientReference = string.Empty;
    [ObservableProperty] private string _clientNotes = string.Empty;
    [ObservableProperty] private string? _clientSelectError;
    [ObservableProperty] private string? _clientAmountError;
    [ObservableProperty] private string? _clientDateError;
    [ObservableProperty] private string? _clientStatusMessage;

    // Ledger Explorer filters & totals
    [ObservableProperty] private LedgerAccount? _ledgerAccountFilter;
    [ObservableProperty] private LedgerEntryType? _ledgerEntryTypeFilter;
    [ObservableProperty] private decimal _ledgerTotalDebit;
    [ObservableProperty] private decimal _ledgerTotalCredit;

    public PaymentsViewModel(IServiceScopeFactory scopeFactory, ILocalizationService localization)
    {
        _scopeFactory = scopeFactory;
        _localization = localization;
    }

    public IReadOnlyList<PaymentMethod> AvailableMethods { get; } = [PaymentMethod.Cash, PaymentMethod.Bank];
    public IReadOnlyList<LedgerAccount?> AvailableLedgerAccounts { get; } =
        [null, .. Enum.GetValues<LedgerAccount>().Cast<LedgerAccount?>()];
    public IReadOnlyList<LedgerEntryType?> AvailableLedgerEntryTypes { get; } =
        [null, .. Enum.GetValues<LedgerEntryType>().Cast<LedgerEntryType?>()];

    public ObservableCollection<ContactSummaryDto> StoresWithPayables { get; } = [];
    public ObservableCollection<PurchaseSummaryDto> StoreUnpaidInvoices { get; } = [];
    public ObservableCollection<ContactSummaryDto> ClientsWithReceivables { get; } = [];
    public ObservableCollection<SalesSummaryDto> ClientUnpaidInvoices { get; } = [];
    public ObservableCollection<PaymentDto> Payments { get; } = [];
    public ObservableCollection<LedgerEntryDto> LedgerEntries { get; } = [];

    public decimal StoreTargetBalance => SelectedStoreInvoice?.RemainingAmount ?? SelectedStore?.OutstandingBalance ?? 0m;
    public decimal ClientTargetBalance => SelectedClientInvoice?.RemainingAmount ?? SelectedClient?.OutstandingBalance ?? 0m;

    partial void OnSelectedStoreChanged(ContactSummaryDto? value)
    {
        StoreSelectError = null;
        StoreAmountError = null;
        SelectedStoreInvoice = null;
        OnPropertyChanged(nameof(StoreTargetBalance));
        _ = LoadStoreUnpaidInvoicesAsync(value?.Id);
    }

    partial void OnSelectedStoreInvoiceChanged(PurchaseSummaryDto? value)
    {
        StoreAmountError = null;
        OnPropertyChanged(nameof(StoreTargetBalance));
    }

    partial void OnStoreAmountTextChanged(string value) => StoreAmountError = null;
    partial void OnStorePaidDateChanged(DateTime? value) => StoreDateError = null;

    partial void OnSelectedClientChanged(ContactSummaryDto? value)
    {
        ClientSelectError = null;
        ClientAmountError = null;
        SelectedClientInvoice = null;
        OnPropertyChanged(nameof(ClientTargetBalance));
        _ = LoadClientUnpaidInvoicesAsync(value?.Id);
    }

    partial void OnSelectedClientInvoiceChanged(SalesSummaryDto? value)
    {
        ClientAmountError = null;
        OnPropertyChanged(nameof(ClientTargetBalance));
    }

    partial void OnClientAmountTextChanged(string value) => ClientAmountError = null;
    partial void OnClientPaidDateChanged(DateTime? value) => ClientDateError = null;

    partial void OnLedgerAccountFilterChanged(LedgerAccount? value) => _ = RefreshLedgerAsync();
    partial void OnLedgerEntryTypeFilterChanged(LedgerEntryType? value) => _ = RefreshLedgerAsync();

    public async Task InitializeAsync()
    {
        await RefreshContactsAsync();
        await RefreshPaymentsAsync();
        await RefreshLedgerAsync();
    }

    private async Task RefreshContactsAsync()
    {
        await using var scope = _scopeFactory.CreateAsyncScope();

        var storesRes = await scope.ServiceProvider.GetRequiredService<ListStoresHandler>()
            .HandleAsync(new ListStoresQuery(IncludeInactive: true), CancellationToken.None);
        if (storesRes.IsSuccess)
        {
            var prevId = SelectedStore?.Id;
            StoresWithPayables.Clear();
            foreach (var s in storesRes.Value.Where(x => x.OutstandingBalance > 0m))
            {
                StoresWithPayables.Add(s);
            }
            SelectedStore = prevId.HasValue ? StoresWithPayables.FirstOrDefault(s => s.Id == prevId.Value) : null;
        }

        var clientsRes = await scope.ServiceProvider.GetRequiredService<ListClientsHandler>()
            .HandleAsync(new ListClientsQuery(IncludeInactive: true), CancellationToken.None);
        if (clientsRes.IsSuccess)
        {
            var prevId = SelectedClient?.Id;
            ClientsWithReceivables.Clear();
            foreach (var c in clientsRes.Value.Where(x => x.OutstandingBalance > 0m))
            {
                ClientsWithReceivables.Add(c);
            }
            SelectedClient = prevId.HasValue ? ClientsWithReceivables.FirstOrDefault(c => c.Id == prevId.Value) : null;
        }
    }

    private async Task LoadStoreUnpaidInvoicesAsync(Guid? storeId)
    {
        StoreUnpaidInvoices.Clear();
        if (!storeId.HasValue) return;

        await using var scope = _scopeFactory.CreateAsyncScope();
        var res = await scope.ServiceProvider.GetRequiredService<ListPurchasesHandler>()
            .HandleAsync(new ListPurchasesQuery(new PurchaseFilter(StoreId: storeId.Value)), CancellationToken.None);
        if (res.IsSuccess)
        {
            foreach (var inv in res.Value.Where(i => i.RemainingAmount > 0m).OrderBy(i => i.InvoiceDateUtc))
            {
                StoreUnpaidInvoices.Add(inv);
            }
        }
    }

    private async Task LoadClientUnpaidInvoicesAsync(Guid? clientId)
    {
        ClientUnpaidInvoices.Clear();
        if (!clientId.HasValue) return;

        await using var scope = _scopeFactory.CreateAsyncScope();
        var res = await scope.ServiceProvider.GetRequiredService<ListSalesHandler>()
            .HandleAsync(new ListSalesQuery(new SalesFilter(ClientId: clientId.Value)), CancellationToken.None);
        if (res.IsSuccess)
        {
            foreach (var inv in res.Value.Where(i => i.RemainingAmount > 0m).OrderBy(i => i.InvoiceDateUtc))
            {
                ClientUnpaidInvoices.Add(inv);
            }
        }
    }

    [RelayCommand]
    private void ClearStoreInvoiceSelection() => SelectedStoreInvoice = null;

    [RelayCommand]
    private void FillFullStoreBalance()
    {
        StoreAmountError = null;
        StoreAmountText = StoreTargetBalance.ToString("0.00", CultureInfo.InvariantCulture);
    }

    [RelayCommand]
    private void ClearClientInvoiceSelection() => SelectedClientInvoice = null;

    [RelayCommand]
    private void FillFullClientBalance()
    {
        ClientAmountError = null;
        ClientAmountText = ClientTargetBalance.ToString("0.00", CultureInfo.InvariantCulture);
    }

    [RelayCommand]
    private async Task PostStorePaymentAsync()
    {
        StoreSelectError = null;
        StoreAmountError = null;
        StoreDateError = null;
        StoreStatusMessage = null;

        var hasError = false;
        if (SelectedStore is null)
        {
            StoreSelectError = _localization.GetString("Pur.Validation.StoreRequired", "Please select a store.");
            hasError = true;
        }

        if (!StorePaidDate.HasValue)
        {
            StoreDateError = _localization.GetString("Pay.Validation.DateRequired", "Please select a payment date.");
            hasError = true;
        }

        if (!TryParseDecimal(StoreAmountText, out var amount) || amount <= 0m)
        {
            StoreAmountError = _localization.GetString("Pay.Validation.AmountRequired", "Enter an amount greater than 0.");
            hasError = true;
        }
        else if (SelectedStore is not null && amount > StoreTargetBalance)
        {
            StoreAmountError = _localization.GetString("Error.Payment.ExceedsBalance", "Payment exceeds the remaining balance.");
            hasError = true;
        }

        if (hasError) return;

        var paidAtUtc = new DateTimeOffset(DateTime.SpecifyKind(StorePaidDate!.Value.Date, DateTimeKind.Utc), TimeSpan.Zero);

        await using var scope = _scopeFactory.CreateAsyncScope();
        var res = await scope.ServiceProvider.GetRequiredService<PayStoreHandler>()
            .HandleAsync(
                new PayStoreCommand(
                    SelectedStore!.Id,
                    amount,
                    StoreMethod,
                    paidAtUtc,
                    SelectedStoreInvoice?.Id,
                    StoreReference,
                    StoreNotes),
                CancellationToken.None);

        if (res.IsFailure)
        {
            ApplyStoreServerError(res.Error);
            return;
        }

        StoreAmountText = "0";
        StoreReference = string.Empty;
        StoreNotes = string.Empty;
        SelectedStoreInvoice = null;
        StoreStatusMessage = string.Format(
            CultureInfo.CurrentCulture,
            _localization.GetString("Pay.StorePaymentSuccess", "Payment {0} recorded successfully."),
            res.Value.PaymentNumber);

        await InitializeAsync();
    }

    [RelayCommand]
    private async Task PostClientReceiptAsync()
    {
        ClientSelectError = null;
        ClientAmountError = null;
        ClientDateError = null;
        ClientStatusMessage = null;

        var hasError = false;
        if (SelectedClient is null)
        {
            ClientSelectError = _localization.GetString("Sal.Validation.ClientRequired", "Please select a client.");
            hasError = true;
        }

        if (!ClientPaidDate.HasValue)
        {
            ClientDateError = _localization.GetString("Pay.Validation.DateRequired", "Please select a payment date.");
            hasError = true;
        }

        if (!TryParseDecimal(ClientAmountText, out var amount) || amount <= 0m)
        {
            ClientAmountError = _localization.GetString("Pay.Validation.AmountRequired", "Enter an amount greater than 0.");
            hasError = true;
        }
        else if (SelectedClient is not null && amount > ClientTargetBalance)
        {
            ClientAmountError = _localization.GetString("Error.Payment.ExceedsBalance", "Payment exceeds the remaining balance.");
            hasError = true;
        }

        if (hasError) return;

        var paidAtUtc = new DateTimeOffset(DateTime.SpecifyKind(ClientPaidDate!.Value.Date, DateTimeKind.Utc), TimeSpan.Zero);

        await using var scope = _scopeFactory.CreateAsyncScope();
        var res = await scope.ServiceProvider.GetRequiredService<ReceiveClientPaymentHandler>()
            .HandleAsync(
                new ReceiveClientPaymentCommand(
                    SelectedClient!.Id,
                    amount,
                    ClientMethod,
                    paidAtUtc,
                    SelectedClientInvoice?.Id,
                    ClientReference,
                    ClientNotes),
                CancellationToken.None);

        if (res.IsFailure)
        {
            ApplyClientServerError(res.Error);
            return;
        }

        ClientAmountText = "0";
        ClientReference = string.Empty;
        ClientNotes = string.Empty;
        SelectedClientInvoice = null;
        ClientStatusMessage = string.Format(
            CultureInfo.CurrentCulture,
            _localization.GetString("Pay.ClientReceiptSuccess", "Receipt {0} recorded successfully."),
            res.Value.PaymentNumber);

        await InitializeAsync();
    }

    [RelayCommand]
    private async Task RefreshPaymentsAsync()
    {
        await using var scope = _scopeFactory.CreateAsyncScope();
        var res = await scope.ServiceProvider.GetRequiredService<ListPaymentsHandler>()
            .HandleAsync(new ListPaymentsQuery(new PaymentFilter()), CancellationToken.None);
        if (res.IsSuccess)
        {
            Payments.Clear();
            foreach (var p in res.Value) Payments.Add(p);
        }
    }

    [RelayCommand]
    private async Task RefreshLedgerAsync()
    {
        await using var scope = _scopeFactory.CreateAsyncScope();
        var res = await scope.ServiceProvider.GetRequiredService<QueryLedgerEntriesHandler>()
            .HandleAsync(
                new QueryLedgerEntriesQuery(new LedgerFilter(
                    Account: LedgerAccountFilter,
                    EntryType: LedgerEntryTypeFilter)),
                CancellationToken.None);

        if (res.IsSuccess)
        {
            LedgerEntries.Clear();
            decimal debit = 0m;
            decimal credit = 0m;
            foreach (var e in res.Value)
            {
                LedgerEntries.Add(e);
                debit += e.DebitAmount;
                credit += e.CreditAmount;
            }
            LedgerTotalDebit = debit;
            LedgerTotalCredit = credit;
        }
    }

    private void ApplyStoreServerError(Error error)
    {
        var msg = _localization.GetString($"Error.{error.Code}", error.Message);
        if (error.Code is "Payment.AmountInvalid" or "Payment.ExceedsBalance")
            StoreAmountError = msg;
        else if (error.Code == "Contacts.StoreNotFound")
            StoreSelectError = msg;
        else
            StoreStatusMessage = msg;
    }

    private void ApplyClientServerError(Error error)
    {
        var msg = _localization.GetString($"Error.{error.Code}", error.Message);
        if (error.Code is "Payment.AmountInvalid" or "Payment.ExceedsBalance")
            ClientAmountError = msg;
        else if (error.Code == "Contacts.ClientNotFound")
            ClientSelectError = msg;
        else
            ClientStatusMessage = msg;
    }

    private static bool TryParseDecimal(string? text, out decimal value)
    {
        return decimal.TryParse(text, NumberStyles.Number, CultureInfo.InvariantCulture, out value)
            || decimal.TryParse(text, NumberStyles.Number, CultureInfo.CurrentCulture, out value);
    }
}
