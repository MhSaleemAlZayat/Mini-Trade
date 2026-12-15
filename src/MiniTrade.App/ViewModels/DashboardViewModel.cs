using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.DependencyInjection;
using MiniTrade.App.Services;
using MiniTrade.Application.DTOs;
using MiniTrade.Application.Features.Reports;

namespace MiniTrade.App.ViewModels;

public sealed partial class DashboardViewModel : ObservableObject
{
    private readonly IServiceScopeFactory _scopeFactory;

    [ObservableProperty] private string _currencySymbol = "$";
    [ObservableProperty] private decimal _cashBalance;
    [ObservableProperty] private decimal _totalPayables;
    [ObservableProperty] private decimal _totalReceivables;
    [ObservableProperty] private decimal _inventoryValuation;
    [ObservableProperty] private decimal _monthSalesRevenue;
    [ObservableProperty] private decimal _monthCogs;
    [ObservableProperty] private decimal _monthGrossProfit;
    [ObservableProperty] private decimal _monthPurchasesTotal;

    public DashboardViewModel(IServiceScopeFactory scopeFactory)
    {
        _scopeFactory = scopeFactory;
    }

    public ObservableCollection<LowStockAlertDto> LowStockItems { get; } = [];
    public ObservableCollection<ContactBalanceRowDto> TopUnpaidStores { get; } = [];
    public ObservableCollection<ContactBalanceRowDto> TopUnpaidClients { get; } = [];

    public event EventHandler<NavigationSection>? NavigationRequested;

    [RelayCommand]
    public async Task RefreshAsync()
    {
        await using var scope = _scopeFactory.CreateAsyncScope();
        var res = await scope.ServiceProvider.GetRequiredService<GetDashboardSummaryHandler>()
            .HandleAsync(new GetDashboardSummaryQuery(), CancellationToken.None);

        if (res.IsFailure) return;
        var d = res.Value;

        CurrencySymbol = d.CurrencySymbol;
        CashBalance = d.CashBalance;
        TotalPayables = d.TotalPayables;
        TotalReceivables = d.TotalReceivables;
        InventoryValuation = d.InventoryValuation;
        MonthSalesRevenue = d.MonthSalesRevenue;
        MonthCogs = d.MonthCogs;
        MonthGrossProfit = d.MonthGrossProfit;
        MonthPurchasesTotal = d.MonthPurchasesTotal;

        LowStockItems.Clear();
        foreach (var item in d.LowStockItems) LowStockItems.Add(item);

        TopUnpaidStores.Clear();
        foreach (var store in d.TopUnpaidStores) TopUnpaidStores.Add(store);

        TopUnpaidClients.Clear();
        foreach (var client in d.TopUnpaidClients) TopUnpaidClients.Add(client);
    }

    [RelayCommand]
    private void NavigateTo(NavigationSection section)
    {
        NavigationRequested?.Invoke(this, section);
    }
}
