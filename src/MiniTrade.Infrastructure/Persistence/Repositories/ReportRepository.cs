using Microsoft.EntityFrameworkCore;
using MiniTrade.Application.Abstractions.Persistence;
using MiniTrade.Application.DTOs;
using MiniTrade.Domain.Enums;

namespace MiniTrade.Infrastructure.Persistence.Repositories;

internal sealed class ReportRepository(AppDbContext dbContext) : IReportRepository
{
    public async Task<DashboardSummaryDto> GetDashboardSummaryAsync(DateTimeOffset utcNow, CancellationToken ct)
    {
        var settings = await dbContext.AppSettings.AsNoTracking().FirstOrDefaultAsync(ct);
        var currencySymbol = settings?.CurrencySymbol ?? "$";

        var cashEntries = await dbContext.LedgerEntries
            .AsNoTracking()
            .Where(e => e.Account == LedgerAccount.Cash)
            .ToListAsync(ct);

        var cashBalance = cashEntries.Sum(e => e.DebitAmount.ToDecimal() - e.CreditAmount.ToDecimal());

        var payables = await GetPayablesReportAsync(includeZeroBalances: false, ct);
        var receivables = await GetReceivablesReportAsync(includeZeroBalances: false, ct);

        var items = await dbContext.Items
            .AsNoTracking()
            .Where(i => i.IsActive)
            .ToListAsync(ct);

        var inventoryValuation = items.Sum(i => Math.Round(i.QuantityOnHand * i.AvgUnitCost.ToDecimal(), 2, MidpointRounding.AwayFromZero));

        var lowStock = items
            .Where(i => i.QuantityOnHand <= i.ReorderLevel)
            .OrderBy(i => i.QuantityOnHand)
            .Take(10)
            .Select(i => new LowStockAlertDto(i.Id, i.Sku, i.Name, i.Unit, i.QuantityOnHand, i.ReorderLevel))
            .ToList();

        var todayStart = new DateTimeOffset(utcNow.UtcDateTime.Date, TimeSpan.Zero);
        var monthStart = new DateTimeOffset(new DateTime(utcNow.UtcDateTime.Year, utcNow.UtcDateTime.Month, 1, 0, 0, 0, DateTimeKind.Utc), TimeSpan.Zero);

        var monthSales = await dbContext.SalesInvoices
            .AsNoTracking()
            .Where(s => s.InvoiceDateUtc >= monthStart)
            .ToListAsync(ct);

        var todaySales = monthSales.Where(s => s.InvoiceDateUtc >= todayStart).ToList();

        var monthPurchases = await dbContext.PurchaseInvoices
            .AsNoTracking()
            .Where(p => p.InvoiceDateUtc >= monthStart)
            .ToListAsync(ct);

        var todayRevenue = todaySales.Sum(s => s.Subtotal.ToDecimal());
        var todayProfit = todaySales.Sum(s => s.GrossProfit.ToDecimal());
        var monthRevenue = monthSales.Sum(s => s.Subtotal.ToDecimal());
        var monthCogs = monthSales.Sum(s => s.TotalCogs.ToDecimal());
        var monthProfit = monthRevenue - monthCogs;
        var monthPurchasesTotal = monthPurchases.Sum(p => p.TotalAmount.ToDecimal());

        return new DashboardSummaryDto(
            currencySymbol,
            cashBalance,
            payables.TotalPayables,
            receivables.TotalReceivables,
            inventoryValuation,
            todayRevenue,
            todayProfit,
            monthRevenue,
            monthCogs,
            monthProfit,
            monthPurchasesTotal,
            lowStock,
            payables.Stores.Take(5).ToList(),
            receivables.Clients.Take(5).ToList());
    }

    public async Task<PayablesReportDto> GetPayablesReportAsync(bool includeZeroBalances, CancellationToken ct)
    {
        var stores = await dbContext.Stores.AsNoTracking().OrderBy(s => s.Name).ToListAsync(ct);
        var purchases = await dbContext.PurchaseInvoices.AsNoTracking().ToListAsync(ct);
        var payments = await dbContext.Payments
            .AsNoTracking()
            .Where(p => p.Direction == PaymentDirection.ToStore && p.StoreId != null)
            .ToListAsync(ct);

        var purchasesByStore = purchases.GroupBy(p => p.StoreId).ToDictionary(g => g.Key, g => g.ToList());
        var lastPaymentByStore = payments
            .GroupBy(p => p.StoreId!.Value)
            .ToDictionary(g => g.Key, g => g.Max(x => x.PaidAtUtc));

        var rows = new List<ContactBalanceRowDto>();
        foreach (var store in stores)
        {
            purchasesByStore.TryGetValue(store.Id, out var storePurchases);
            storePurchases ??= [];

            var volume = storePurchases.Sum(p => p.TotalAmount.ToDecimal());
            var settled = storePurchases.Sum(p => p.PaidAmount.ToDecimal());
            var balance = volume - settled;

            if (!includeZeroBalances && balance <= 0m) continue;

            var unpaidCount = storePurchases.Count(p => p.RemainingAmount.IsPositive);
            DateTimeOffset? lastPurchase = storePurchases.Count > 0 ? storePurchases.Max(p => p.InvoiceDateUtc) : null;
            DateTimeOffset? lastPay = lastPaymentByStore.TryGetValue(store.Id, out var lp) ? lp : null;
            DateTimeOffset? lastActivity = (lastPurchase, lastPay) switch
            {
                (not null, not null) => lastPurchase > lastPay ? lastPurchase : lastPay,
                (not null, null) => lastPurchase,
                _ => lastPay
            };

            rows.Add(new ContactBalanceRowDto(
                store.Id, store.Name, store.Phone, volume, settled, balance, unpaidCount, lastActivity));
        }

        var ordered = rows.OrderByDescending(r => r.OutstandingBalance).ThenBy(r => r.ContactName).ToList();
        return new PayablesReportDto(
            ordered.Sum(r => r.TotalVolume),
            ordered.Sum(r => r.TotalSettled),
            ordered.Sum(r => r.OutstandingBalance),
            ordered);
    }

    public async Task<ReceivablesReportDto> GetReceivablesReportAsync(bool includeZeroBalances, CancellationToken ct)
    {
        var clients = await dbContext.Clients.AsNoTracking().OrderBy(c => c.Name).ToListAsync(ct);
        var sales = await dbContext.SalesInvoices.AsNoTracking().ToListAsync(ct);
        var receipts = await dbContext.Payments
            .AsNoTracking()
            .Where(p => p.Direction == PaymentDirection.FromClient && p.ClientId != null)
            .ToListAsync(ct);

        var salesByClient = sales.GroupBy(s => s.ClientId).ToDictionary(g => g.Key, g => g.ToList());
        var lastReceiptByClient = receipts
            .GroupBy(p => p.ClientId!.Value)
            .ToDictionary(g => g.Key, g => g.Max(x => x.PaidAtUtc));

        var rows = new List<ContactBalanceRowDto>();
        foreach (var client in clients)
        {
            salesByClient.TryGetValue(client.Id, out var clientSales);
            clientSales ??= [];

            var volume = clientSales.Sum(s => s.TotalAmount.ToDecimal());
            var settled = clientSales.Sum(s => s.PaidAmount.ToDecimal());
            var balance = volume - settled;

            if (!includeZeroBalances && balance <= 0m) continue;

            var unpaidCount = clientSales.Count(s => s.RemainingAmount.IsPositive);
            DateTimeOffset? lastSale = clientSales.Count > 0 ? clientSales.Max(s => s.InvoiceDateUtc) : null;
            DateTimeOffset? lastRct = lastReceiptByClient.TryGetValue(client.Id, out var lr) ? lr : null;
            DateTimeOffset? lastActivity = (lastSale, lastRct) switch
            {
                (not null, not null) => lastSale > lastRct ? lastSale : lastRct,
                (not null, null) => lastSale,
                _ => lastRct
            };

            rows.Add(new ContactBalanceRowDto(
                client.Id, client.Name, client.Phone, volume, settled, balance, unpaidCount, lastActivity));
        }

        var ordered = rows.OrderByDescending(r => r.OutstandingBalance).ThenBy(r => r.ContactName).ToList();
        return new ReceivablesReportDto(
            ordered.Sum(r => r.TotalVolume),
            ordered.Sum(r => r.TotalSettled),
            ordered.Sum(r => r.OutstandingBalance),
            ordered);
    }

    public async Task<InventoryValuationReportDto> GetInventoryValuationAsync(
        IReadOnlyList<Guid>? categoryIds,
        IReadOnlyList<Guid>? itemTypeIds,
        bool lowStockOnly,
        CancellationToken ct)
    {
        var items = await dbContext.Items
            .AsNoTracking()
            .Where(i => i.IsActive)
            .Include(i => i.Categories).ThenInclude(ic => ic.Category)
            .Include(i => i.ItemTypes).ThenInclude(it => it.ItemType)
            .OrderBy(i => i.Name)
            .ToListAsync(ct);

        IEnumerable<Domain.Entities.Item> filtered = items;

        if (categoryIds is { Count: > 0 })
        {
            var catSet = categoryIds.ToHashSet();
            filtered = filtered.Where(i => i.Categories.Any(c => catSet.Contains(c.CategoryId)));
        }

        if (itemTypeIds is { Count: > 0 })
        {
            var typeSet = itemTypeIds.ToHashSet();
            filtered = filtered.Where(i => i.ItemTypes.Any(t => typeSet.Contains(t.ItemTypeId)));
        }

        if (lowStockOnly)
        {
            filtered = filtered.Where(i => i.QuantityOnHand <= i.ReorderLevel);
        }

        var rows = filtered.Select(i =>
        {
            var avgCost = i.AvgUnitCost.ToDecimal();
            var totalVal = Math.Round(i.QuantityOnHand * avgCost, 2, MidpointRounding.AwayFromZero);
            var cats = string.Join(", ", i.Categories.Select(c => c.Category?.Name).Where(n => !string.IsNullOrWhiteSpace(n)));
            var types = string.Join(", ", i.ItemTypes.Select(t => t.ItemType?.Name).Where(n => !string.IsNullOrWhiteSpace(n)));
            return new InventoryValuationRowDto(
                i.Id,
                i.Sku,
                i.Name,
                i.Unit,
                cats,
                types,
                i.QuantityOnHand,
                avgCost,
                totalVal,
                i.ReorderLevel,
                i.QuantityOnHand <= i.ReorderLevel);
        }).ToList();

        return new InventoryValuationReportDto(
            rows.Count,
            rows.Count(r => r.IsLowStock),
            rows.Sum(r => r.TotalStockValue),
            rows);
    }

    public async Task<ProfitAndLossReportDto> GetProfitAndLossAsync(DateTimeOffset fromDateUtc, DateTimeOffset toDateUtc, CancellationToken ct)
    {
        var sales = await dbContext.SalesInvoices
            .AsNoTracking()
            .Where(s => s.InvoiceDateUtc >= fromDateUtc && s.InvoiceDateUtc <= toDateUtc)
            .ToListAsync(ct);

        var purchases = await dbContext.PurchaseInvoices
            .AsNoTracking()
            .Where(p => p.InvoiceDateUtc >= fromDateUtc && p.InvoiceDateUtc <= toDateUtc)
            .ToListAsync(ct);

        var cashEntries = await dbContext.LedgerEntries
            .AsNoTracking()
            .Where(e => e.Account == LedgerAccount.Cash && e.OccurredAtUtc >= fromDateUtc && e.OccurredAtUtc <= toDateUtc)
            .ToListAsync(ct);

        var grossSales = sales.Sum(s => s.Subtotal.ToDecimal());
        var totalCogs = sales.Sum(s => s.TotalCogs.ToDecimal());
        var grossProfit = grossSales - totalCogs;
        var marginPct = grossSales > 0m
            ? Math.Round((grossProfit / grossSales) * 100m, 2, MidpointRounding.AwayFromZero)
            : 0m;

        var taxCollected = sales.Sum(s => s.TaxAmount.ToDecimal());
        var taxPaid = purchases.Sum(p => p.TaxAmount.ToDecimal());
        var cashIn = cashEntries.Sum(e => e.DebitAmount.ToDecimal());
        var cashOut = cashEntries.Sum(e => e.CreditAmount.ToDecimal());

        return new ProfitAndLossReportDto(
            fromDateUtc,
            toDateUtc,
            sales.Count,
            purchases.Count,
            grossSales,
            totalCogs,
            grossProfit,
            marginPct,
            taxCollected,
            taxPaid,
            taxCollected - taxPaid,
            cashIn,
            cashOut,
            cashIn - cashOut);
    }

    public async Task<ProductionHistoryReportDto> GetProductionHistoryAsync(
        DateTimeOffset? fromDateUtc,
        DateTimeOffset? toDateUtc,
        Guid? outputItemId,
        CancellationToken ct)
    {
        var query = dbContext.ProductionOrders
            .AsNoTracking()
            .Include(o => o.Consumptions)
            .AsQueryable();

        if (fromDateUtc.HasValue)
        {
            query = query.Where(o => o.ProducedAtUtc >= fromDateUtc.Value);
        }

        if (toDateUtc.HasValue)
        {
            query = query.Where(o => o.ProducedAtUtc <= toDateUtc.Value);
        }

        if (outputItemId.HasValue)
        {
            query = query.Where(o => o.OutputItemId == outputItemId.Value);
        }

        var orders = await query.OrderByDescending(o => o.ProducedAtUtc).ToListAsync(ct);
        var itemIds = orders
            .Select(o => o.OutputItemId)
            .Concat(orders.SelectMany(o => o.Consumptions.Select(c => c.ComponentItemId)))
            .Distinct()
            .ToList();

        var itemsLookup = itemIds.Count == 0
            ? new Dictionary<Guid, Domain.Entities.Item>()
            : await dbContext.Items.AsNoTracking().Where(i => itemIds.Contains(i.Id)).ToDictionaryAsync(i => i.Id, ct);

        var dtos = orders.Select(o =>
        {
            itemsLookup.TryGetValue(o.OutputItemId, out var outItem);
            var cons = o.Consumptions.Select(c =>
            {
                itemsLookup.TryGetValue(c.ComponentItemId, out var comp);
                return new ProductionConsumptionDto(
                    c.Id,
                    c.ComponentItemId,
                    comp?.Sku ?? string.Empty,
                    comp?.Name ?? string.Empty,
                    comp?.Unit ?? string.Empty,
                    c.QuantityUsed,
                    c.UnitCostAtConsumption.ToDecimal(),
                    c.LineTotalCost.ToDecimal());
            }).ToList();

            return new ProductionOrderDto(
                o.Id,
                o.OrderNumber,
                o.BomRecipeId,
                o.OutputItemId,
                outItem?.Sku ?? string.Empty,
                outItem?.Name ?? string.Empty,
                outItem?.Unit ?? string.Empty,
                o.OutputQuantity,
                o.ComponentsTotalCost.ToDecimal(),
                o.LaborOrOverheadCost.ToDecimal(),
                o.TotalCost.ToDecimal(),
                o.UnitCost.ToDecimal(),
                o.ProducedAtUtc,
                o.Notes,
                cons);
        }).ToList();

        return new ProductionHistoryReportDto(
            dtos.Count,
            dtos.Sum(d => d.OutputQuantity),
            dtos.Sum(d => d.ComponentsTotalCost),
            dtos.Sum(d => d.LaborOrOverheadCost),
            dtos.Sum(d => d.TotalCost),
            dtos);
    }
}
