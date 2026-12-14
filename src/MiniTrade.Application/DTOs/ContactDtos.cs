namespace MiniTrade.Application.DTOs;

public sealed record ContactSummaryDto(
    Guid Id,
    string Name,
    string? Phone,
    string? Address,
    string? Notes,
    bool IsActive,
    decimal TotalVolume,
    decimal TotalSettled,
    decimal OutstandingBalance,
    DateTimeOffset CreatedAtUtc);

public sealed record ContactStatementLineDto(
    DateTimeOffset DateUtc,
    string EntryType,
    string ReferenceNumber,
    decimal DebitAmount,
    decimal CreditAmount,
    decimal RunningBalance,
    string? Notes);

public sealed record ContactStatementDto(
    ContactSummaryDto Contact,
    IReadOnlyList<ContactStatementLineDto> Lines);
