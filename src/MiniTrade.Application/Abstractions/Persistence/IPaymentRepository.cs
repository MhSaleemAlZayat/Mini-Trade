using MiniTrade.Application.DTOs;
using MiniTrade.Domain.Entities;
using MiniTrade.Domain.Enums;

namespace MiniTrade.Application.Abstractions.Persistence;

public interface IPaymentRepository
{
    Task<string> GetNextPaymentNumberAsync(PaymentDirection direction, CancellationToken ct);
    Task AddAsync(Payment payment, CancellationToken ct);
    Task<IReadOnlyList<PaymentDto>> ListAsync(PaymentFilter filter, CancellationToken ct);
}
