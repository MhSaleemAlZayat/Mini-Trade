using System.Diagnostics;
using Microsoft.Extensions.Logging;
using MiniTrade.Application.Abstractions.Persistence;
using MiniTrade.Application.Abstractions.Security;
using MiniTrade.Application.Abstractions.Time;
using MiniTrade.Application.Common;
using MiniTrade.Application.DTOs;
using MiniTrade.Domain.Common;

namespace MiniTrade.Application.Features.Reports;

public sealed record GetDashboardSummaryQuery;

public sealed class GetDashboardSummaryHandler(
    IReportRepository reports,
    ICurrentUserService currentUser,
    IDateTimeProvider clock,
    ILogger<GetDashboardSummaryHandler> logger)
{
    public async Task<Result<DashboardSummaryDto>> HandleAsync(GetDashboardSummaryQuery query, CancellationToken ct)
    {
        var auth = AuthGuard.EnsureAuthenticated(currentUser);
        if (auth.IsFailure) return auth.Error;

        var sw = Stopwatch.StartNew();
        var dto = await reports.GetDashboardSummaryAsync(clock.UtcNow, ct);
        sw.Stop();
        if (sw.ElapsedMilliseconds > 1000)
        {
            logger.LogWarning("Dashboard summary query took {ElapsedMs} ms", sw.ElapsedMilliseconds);
        }

        return dto;
    }
}

public sealed record GetPayablesReportQuery(bool IncludeZeroBalances = false);

public sealed class GetPayablesReportHandler(
    IReportRepository reports,
    ICurrentUserService currentUser,
    ILogger<GetPayablesReportHandler> logger)
{
    public async Task<Result<PayablesReportDto>> HandleAsync(GetPayablesReportQuery query, CancellationToken ct)
    {
        var auth = AuthGuard.EnsureAuthenticated(currentUser);
        if (auth.IsFailure) return auth.Error;

        var sw = Stopwatch.StartNew();
        var dto = await reports.GetPayablesReportAsync(query.IncludeZeroBalances, ct);
        sw.Stop();
        if (sw.ElapsedMilliseconds > 1000)
        {
            logger.LogWarning("Payables report query took {ElapsedMs} ms", sw.ElapsedMilliseconds);
        }

        return dto;
    }
}

public sealed record GetReceivablesReportQuery(bool IncludeZeroBalances = false);

public sealed class GetReceivablesReportHandler(
    IReportRepository reports,
    ICurrentUserService currentUser,
    ILogger<GetReceivablesReportHandler> logger)
{
    public async Task<Result<ReceivablesReportDto>> HandleAsync(GetReceivablesReportQuery query, CancellationToken ct)
    {
        var auth = AuthGuard.EnsureAuthenticated(currentUser);
        if (auth.IsFailure) return auth.Error;

        var sw = Stopwatch.StartNew();
        var dto = await reports.GetReceivablesReportAsync(query.IncludeZeroBalances, ct);
        sw.Stop();
        if (sw.ElapsedMilliseconds > 1000)
        {
            logger.LogWarning("Receivables report query took {ElapsedMs} ms", sw.ElapsedMilliseconds);
        }

        return dto;
    }
}

public sealed record GetInventoryValuationQuery(
    IReadOnlyList<Guid>? CategoryIds = null,
    IReadOnlyList<Guid>? ItemTypeIds = null,
    bool LowStockOnly = false);

public sealed class GetInventoryValuationHandler(
    IReportRepository reports,
    ICurrentUserService currentUser,
    ILogger<GetInventoryValuationHandler> logger)
{
    public async Task<Result<InventoryValuationReportDto>> HandleAsync(GetInventoryValuationQuery query, CancellationToken ct)
    {
        var auth = AuthGuard.EnsureAuthenticated(currentUser);
        if (auth.IsFailure) return auth.Error;

        var sw = Stopwatch.StartNew();
        var dto = await reports.GetInventoryValuationAsync(query.CategoryIds, query.ItemTypeIds, query.LowStockOnly, ct);
        sw.Stop();
        if (sw.ElapsedMilliseconds > 1000)
        {
            logger.LogWarning("Inventory valuation query took {ElapsedMs} ms", sw.ElapsedMilliseconds);
        }

        return dto;
    }
}

public sealed record GetProfitAndLossQuery(DateTimeOffset FromDateUtc, DateTimeOffset ToDateUtc);

public sealed class GetProfitAndLossHandler(
    IReportRepository reports,
    ICurrentUserService currentUser,
    ILogger<GetProfitAndLossHandler> logger)
{
    public async Task<Result<ProfitAndLossReportDto>> HandleAsync(GetProfitAndLossQuery query, CancellationToken ct)
    {
        var auth = AuthGuard.EnsureAuthenticated(currentUser);
        if (auth.IsFailure) return auth.Error;

        if (query.FromDateUtc > query.ToDateUtc)
        {
            return Error.Validation("Reports.InvalidDateRange", "Start date must be on or before end date.");
        }

        var sw = Stopwatch.StartNew();
        var dto = await reports.GetProfitAndLossAsync(query.FromDateUtc, query.ToDateUtc, ct);
        sw.Stop();
        if (sw.ElapsedMilliseconds > 1000)
        {
            logger.LogWarning("Profit and Loss query took {ElapsedMs} ms", sw.ElapsedMilliseconds);
        }

        return dto;
    }
}

public sealed record GetProductionHistoryQuery(
    DateTimeOffset? FromDateUtc = null,
    DateTimeOffset? ToDateUtc = null,
    Guid? OutputItemId = null);

public sealed class GetProductionHistoryHandler(
    IReportRepository reports,
    ICurrentUserService currentUser,
    ILogger<GetProductionHistoryHandler> logger)
{
    public async Task<Result<ProductionHistoryReportDto>> HandleAsync(GetProductionHistoryQuery query, CancellationToken ct)
    {
        var auth = AuthGuard.EnsureAuthenticated(currentUser);
        if (auth.IsFailure) return auth.Error;

        if (query.FromDateUtc.HasValue && query.ToDateUtc.HasValue && query.FromDateUtc > query.ToDateUtc)
        {
            return Error.Validation("Reports.InvalidDateRange", "Start date must be on or before end date.");
        }

        var sw = Stopwatch.StartNew();
        var dto = await reports.GetProductionHistoryAsync(query.FromDateUtc, query.ToDateUtc, query.OutputItemId, ct);
        sw.Stop();
        if (sw.ElapsedMilliseconds > 1000)
        {
            logger.LogWarning("Production history query took {ElapsedMs} ms", sw.ElapsedMilliseconds);
        }

        return dto;
    }
}
