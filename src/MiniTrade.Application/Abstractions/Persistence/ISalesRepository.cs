using MiniTrade.Application.DTOs;
using MiniTrade.Domain.Entities;

namespace MiniTrade.Application.Abstractions.Persistence;

public interface ISalesRepository
{
    Task<string> GetNextInvoiceNumberAsync(CancellationToken ct);
    Task<SalesInvoice?> GetByIdAsync(Guid id, CancellationToken ct);
    Task<SalesDetailDto?> GetDetailByIdAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<SalesSummaryDto>> ListAsync(SalesFilter filter, CancellationToken ct);
    Task<IReadOnlyList<SalesInvoice>> ListUnpaidByClientAsync(Guid clientId, CancellationToken ct);
    Task AddAsync(SalesInvoice invoice, CancellationToken ct);
}
