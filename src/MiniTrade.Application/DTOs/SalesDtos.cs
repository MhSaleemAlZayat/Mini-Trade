using MiniTrade.Domain.Enums;

namespace MiniTrade.Application.DTOs;

public sealed record SalesLineInputDto(Guid ItemId, decimal Quantity, decimal UnitPrice);

public sealed record SalesLineDto(
    Guid Id,
    Guid ItemId,
    string ItemSku,
    string ItemName,
    string Unit,
    decimal Quantity,
    decimal UnitPrice,
    decimal UnitCostAtSale,
    decimal LineNetTotal,
    decimal LineTaxAmount,
    decimal LineGrossTotal,
    decimal LineCogs);

public sealed record SalesSummaryDto(
    Guid Id,
    string InvoiceNumber,
    Guid ClientId,
    string ClientName,
    DateTimeOffset InvoiceDateUtc,
    decimal Subtotal,
    decimal TaxAmount,
    decimal TotalAmount,
    decimal PaidAmount,
    decimal RemainingAmount,
    decimal TotalCogs,
    decimal GrossProfit,
    PaymentStatus Status);

public sealed record SalesDetailDto(
    Guid Id,
    string InvoiceNumber,
    Guid ClientId,
    string ClientName,
    string? ClientPhone,
    string? ClientAddress,
    DateTimeOffset InvoiceDateUtc,
    TaxMode TaxMode,
    decimal TaxRatePercent,
    decimal Subtotal,
    decimal TaxAmount,
    decimal TotalAmount,
    decimal PaidAmount,
    decimal RemainingAmount,
    decimal TotalCogs,
    decimal GrossProfit,
    PaymentStatus Status,
    string? Notes,
    IReadOnlyList<SalesLineDto> Lines);

public sealed record SalesFilter(
    Guid? ClientId = null,
    DateTimeOffset? FromDateUtc = null,
    DateTimeOffset? ToDateUtc = null,
    PaymentStatus? Status = null);

public sealed record SalesInvoicePdfModel(
    string BusinessName,
    string? BusinessPhone,
    string? BusinessAddress,
    string? BusinessTaxNumber,
    string CurrencySymbol,
    SalesDetailDto Invoice);
