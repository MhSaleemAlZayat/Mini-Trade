using MiniTrade.Application.DTOs;
using MiniTrade.Domain.Entities;

namespace MiniTrade.Application.Abstractions.Persistence;

public interface IPurchaseRepository
{
    Task<string> GetNextInvoiceNumberAsync(CancellationToken ct);
    Task<PurchaseInvoice?> GetByIdAsync(Guid id, CancellationToken ct);
    Task<PurchaseDetailDto?> GetDetailByIdAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<PurchaseSummaryDto>> ListAsync(PurchaseFilter filter, CancellationToken ct);
    Task<IReadOnlyList<PurchaseInvoice>> ListUnpaidByStoreAsync(Guid storeId, CancellationToken ct);
    Task AddAsync(PurchaseInvoice invoice, CancellationToken ct);
}

public interface ILedgerRepository
{
    Task AddRangeAsync(IEnumerable<LedgerEntry> entries, CancellationToken ct);
    Task<IReadOnlyList<LedgerEntryDto>> QueryAsync(LedgerFilter filter, CancellationToken ct);
}
