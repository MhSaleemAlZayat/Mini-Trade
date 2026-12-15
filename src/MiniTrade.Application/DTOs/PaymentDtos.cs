using MiniTrade.Domain.Enums;

namespace MiniTrade.Application.DTOs;

public sealed record PaymentDto(
    Guid Id,
    string PaymentNumber,
    PaymentDirection Direction,
    Guid ContactId,
    string ContactName,
    Guid? InvoiceId,
    string? InvoiceNumber,
    decimal Amount,
    PaymentMethod Method,
    DateTimeOffset PaidAtUtc,
    string? Reference,
    string? Notes);

public sealed record PaymentFilter(
    PaymentDirection? Direction = null,
    Guid? StoreId = null,
    Guid? ClientId = null,
    DateTimeOffset? FromDateUtc = null,
    DateTimeOffset? ToDateUtc = null);

public sealed record LedgerEntryDto(
    Guid Id,
    Guid TransactionGroupId,
    DateTimeOffset OccurredAtUtc,
    LedgerEntryType EntryType,
    string ReferenceType,
    Guid ReferenceId,
    LedgerAccount Account,
    decimal DebitAmount,
    decimal CreditAmount,
    string Description);

public sealed record LedgerFilter(
    DateTimeOffset? FromDateUtc = null,
    DateTimeOffset? ToDateUtc = null,
    LedgerAccount? Account = null,
    LedgerEntryType? EntryType = null);
