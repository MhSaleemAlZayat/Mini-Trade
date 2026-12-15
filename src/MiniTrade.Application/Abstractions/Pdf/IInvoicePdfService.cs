using MiniTrade.Application.DTOs;
using MiniTrade.Domain.Common;
using MiniTrade.Domain.Enums;

namespace MiniTrade.Application.Abstractions.Pdf;

public interface IInvoicePdfService
{
    Task<Result<string>> GenerateSalesInvoicePdfAsync(
        SalesInvoicePdfModel model,
        string outputPath,
        AppLanguage language,
        CancellationToken ct);
}
