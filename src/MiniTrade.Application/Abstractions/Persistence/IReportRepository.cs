using MiniTrade.Application.DTOs;

namespace MiniTrade.Application.Abstractions.Persistence;

public interface IReportRepository
{
    Task<DashboardSummaryDto> GetDashboardSummaryAsync(DateTimeOffset utcNow, CancellationToken ct);
    Task<PayablesReportDto> GetPayablesReportAsync(bool includeZeroBalances, CancellationToken ct);
    Task<ReceivablesReportDto> GetReceivablesReportAsync(bool includeZeroBalances, CancellationToken ct);
    Task<InventoryValuationReportDto> GetInventoryValuationAsync(
        IReadOnlyList<Guid>? categoryIds,
        IReadOnlyList<Guid>? itemTypeIds,
        bool lowStockOnly,
        CancellationToken ct);
    Task<ProfitAndLossReportDto> GetProfitAndLossAsync(DateTimeOffset fromDateUtc, DateTimeOffset toDateUtc, CancellationToken ct);
    Task<ProductionHistoryReportDto> GetProductionHistoryAsync(
        DateTimeOffset? fromDateUtc,
        DateTimeOffset? toDateUtc,
        Guid? outputItemId,
        CancellationToken ct);
}
