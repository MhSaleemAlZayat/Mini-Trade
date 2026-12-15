using Microsoft.EntityFrameworkCore;
using MiniTrade.Application.Abstractions.Persistence;
using MiniTrade.Application.DTOs;
using MiniTrade.Domain.Entities;
using MiniTrade.Domain.Enums;

namespace MiniTrade.Infrastructure.Persistence.Repositories;

internal sealed class PaymentRepository(AppDbContext dbContext) : IPaymentRepository
{
    public async Task<string> GetNextPaymentNumberAsync(PaymentDirection direction, CancellationToken ct)
    {
        var prefix = direction == PaymentDirection.ToStore ? "PAY" : "RCT";
        var count = await dbContext.Payments.CountAsync(p => p.Direction == direction, ct);
        var next = count + 1;
        while (await dbContext.Payments.AnyAsync(p => p.PaymentNumber == $"{prefix}-{next:D5}", ct))
        {
            next++;
        }

        return $"{prefix}-{next:D5}";
    }

    public async Task AddAsync(Payment payment, CancellationToken ct)
        => await dbContext.Payments.AddAsync(payment, ct);

    public async Task<IReadOnlyList<PaymentDto>> ListAsync(PaymentFilter filter, CancellationToken ct)
    {
        var query = dbContext.Payments.AsNoTracking().AsQueryable();

        if (filter.Direction.HasValue)
        {
            query = query.Where(p => p.Direction == filter.Direction.Value);
        }

        if (filter.StoreId.HasValue)
        {
            query = query.Where(p => p.StoreId == filter.StoreId.Value);
        }

        if (filter.ClientId.HasValue)
        {
            query = query.Where(p => p.ClientId == filter.ClientId.Value);
        }

        if (filter.FromDateUtc.HasValue)
        {
            query = query.Where(p => p.PaidAtUtc >= filter.FromDateUtc.Value);
        }

        if (filter.ToDateUtc.HasValue)
        {
            query = query.Where(p => p.PaidAtUtc <= filter.ToDateUtc.Value);
        }

        var payments = await query.OrderByDescending(p => p.PaidAtUtc).ToListAsync(ct);

        var storeIds = payments.Where(p => p.StoreId.HasValue).Select(p => p.StoreId!.Value).Distinct().ToList();
        var clientIds = payments.Where(p => p.ClientId.HasValue).Select(p => p.ClientId!.Value).Distinct().ToList();
        var purIds = payments.Where(p => p.PurchaseInvoiceId.HasValue).Select(p => p.PurchaseInvoiceId!.Value).Distinct().ToList();
        var salIds = payments.Where(p => p.SalesInvoiceId.HasValue).Select(p => p.SalesInvoiceId!.Value).Distinct().ToList();

        var storeNames = storeIds.Count == 0
            ? new Dictionary<Guid, string>()
            : await dbContext.Stores.AsNoTracking().Where(s => storeIds.Contains(s.Id)).ToDictionaryAsync(s => s.Id, s => s.Name, ct);

        var clientNames = clientIds.Count == 0
            ? new Dictionary<Guid, string>()
            : await dbContext.Clients.AsNoTracking().Where(c => clientIds.Contains(c.Id)).ToDictionaryAsync(c => c.Id, c => c.Name, ct);

        var purNumbers = purIds.Count == 0
            ? new Dictionary<Guid, string>()
            : await dbContext.PurchaseInvoices.AsNoTracking().Where(p => purIds.Contains(p.Id)).ToDictionaryAsync(p => p.Id, p => p.InvoiceNumber, ct);

        var salNumbers = salIds.Count == 0
            ? new Dictionary<Guid, string>()
            : await dbContext.SalesInvoices.AsNoTracking().Where(s => salIds.Contains(s.Id)).ToDictionaryAsync(s => s.Id, s => s.InvoiceNumber, ct);

        return payments.Select(p =>
        {
            var isStore = p.Direction == PaymentDirection.ToStore;
            var contactId = isStore ? p.StoreId ?? Guid.Empty : p.ClientId ?? Guid.Empty;
            var contactName = isStore
                ? storeNames.GetValueOrDefault(contactId, string.Empty)
                : clientNames.GetValueOrDefault(contactId, string.Empty);

            var invoiceId = isStore ? p.PurchaseInvoiceId : p.SalesInvoiceId;
            string? invoiceNumber = null;
            if (invoiceId.HasValue)
            {
                invoiceNumber = isStore
                    ? purNumbers.GetValueOrDefault(invoiceId.Value)
                    : salNumbers.GetValueOrDefault(invoiceId.Value);
            }

            return new PaymentDto(
                p.Id,
                p.PaymentNumber,
                p.Direction,
                contactId,
                contactName,
                invoiceId,
                invoiceNumber,
                p.Amount.ToDecimal(),
                p.Method,
                p.PaidAtUtc,
                p.Reference,
                p.Notes);
        }).ToList();
    }
}
