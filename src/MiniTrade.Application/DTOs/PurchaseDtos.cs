using MiniTrade.Domain.Enums;

namespace MiniTrade.Application.DTOs;

public sealed record PurchaseLineInputDto(Guid ItemId, decimal Quantity, decimal UnitPrice);

public sealed record PurchaseLineDto(
    Guid Id,
    Guid ItemId,
    string ItemSku,
    string ItemName,
    string Unit,
    decimal Quantity,
    decimal UnitPrice,
    decimal LineNetTotal,
    decimal LineTaxAmount,
    decimal LineGrossTotal);

public sealed record PurchaseSummaryDto(
    Guid Id,
    string InvoiceNumber,
    Guid StoreId,
    string StoreName,
    DateTimeOffset InvoiceDateUtc,
    decimal Subtotal,
    decimal TaxAmount,
    decimal TotalAmount,
    decimal PaidAmount,
    decimal RemainingAmount,
    PaymentStatus Status);

public sealed record PurchaseDetailDto(
    Guid Id,
    string InvoiceNumber,
    Guid StoreId,
    string StoreName,
    DateTimeOffset InvoiceDateUtc,
    TaxMode TaxMode,
    decimal TaxRatePercent,
    decimal Subtotal,
    decimal TaxAmount,
    decimal TotalAmount,
    decimal PaidAmount,
    decimal RemainingAmount,
    PaymentStatus Status,
    string? Notes,
    IReadOnlyList<PurchaseLineDto> Lines);

public sealed record PurchaseFilter(
    Guid? StoreId = null,
    DateTimeOffset? FromDateUtc = null,
    DateTimeOffset? ToDateUtc = null,
    PaymentStatus? Status = null);
