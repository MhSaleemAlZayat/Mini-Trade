namespace MiniTrade.Application.DTOs;

public sealed record LowStockAlertDto(
    Guid ItemId,
    string Sku,
    string Name,
    string Unit,
    decimal QuantityOnHand,
    decimal ReorderLevel);

public sealed record ContactBalanceRowDto(
    Guid ContactId,
    string ContactName,
    string? Phone,
    decimal TotalVolume,
    decimal TotalSettled,
    decimal OutstandingBalance,
    int UnpaidInvoiceCount,
    DateTimeOffset? LastActivityUtc);

public sealed record DashboardSummaryDto(
    string CurrencySymbol,
    decimal CashBalance,
    decimal TotalPayables,
    decimal TotalReceivables,
    decimal InventoryValuation,
    decimal TodaySalesRevenue,
    decimal TodayGrossProfit,
    decimal MonthSalesRevenue,
    decimal MonthCogs,
    decimal MonthGrossProfit,
    decimal MonthPurchasesTotal,
    IReadOnlyList<LowStockAlertDto> LowStockItems,
    IReadOnlyList<ContactBalanceRowDto> TopUnpaidStores,
    IReadOnlyList<ContactBalanceRowDto> TopUnpaidClients);

public sealed record PayablesReportDto(
    decimal TotalPurchased,
    decimal TotalPaid,
    decimal TotalPayables,
    IReadOnlyList<ContactBalanceRowDto> Stores);

public sealed record ReceivablesReportDto(
    decimal TotalSold,
    decimal TotalCollected,
    decimal TotalReceivables,
    IReadOnlyList<ContactBalanceRowDto> Clients);

public sealed record InventoryValuationRowDto(
    Guid ItemId,
    string Sku,
    string Name,
    string Unit,
    string CategoriesDisplay,
    string TypesDisplay,
    decimal QuantityOnHand,
    decimal AvgUnitCost,
    decimal TotalStockValue,
    decimal ReorderLevel,
    bool IsLowStock);

public sealed record InventoryValuationReportDto(
    int TotalItems,
    int LowStockCount,
    decimal TotalValuation,
    IReadOnlyList<InventoryValuationRowDto> Items);

public sealed record ProfitAndLossReportDto(
    DateTimeOffset FromDateUtc,
    DateTimeOffset ToDateUtc,
    int SalesCount,
    int PurchasesCount,
    decimal GrossSalesRevenue,
    decimal TotalCogs,
    decimal GrossProfit,
    decimal GrossMarginPercent,
    decimal TaxCollected,
    decimal TaxPaid,
    decimal NetTaxLiability,
    decimal CashInflow,
    decimal CashOutflow,
    decimal NetCashChange);

public sealed record ProductionHistoryReportDto(
    int TotalOrders,
    decimal TotalOutputQuantity,
    decimal TotalComponentsCost,
    decimal TotalLaborCost,
    decimal TotalProductionCost,
    IReadOnlyList<ProductionOrderDto> Orders);
