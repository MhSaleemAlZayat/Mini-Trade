using System.Diagnostics;
using Microsoft.Extensions.Logging;
using MiniTrade.Application.Abstractions.Diagnostics;
using MiniTrade.Application.Abstractions.Pdf;
using MiniTrade.Application.Abstractions.Persistence;
using MiniTrade.Application.Abstractions.Security;
using MiniTrade.Application.Common;
using MiniTrade.Application.DTOs;
using MiniTrade.Domain.Common;
using MiniTrade.Domain.Enums;

namespace MiniTrade.Application.Features.Sales;

public sealed record ListSalesQuery(SalesFilter Filter);

public sealed class ListSalesHandler(
    ISalesRepository sales,
    ICurrentUserService currentUser)
{
    public async Task<Result<IReadOnlyList<SalesSummaryDto>>> HandleAsync(ListSalesQuery query, CancellationToken ct)
    {
        var auth = AuthGuard.EnsureAuthenticated(currentUser);
        if (auth.IsFailure) return auth.Error;

        var list = await sales.ListAsync(query.Filter, ct);
        return Result.Success(list);
    }
}

public sealed record GetSalesDetailQuery(Guid SalesInvoiceId);

public sealed class GetSalesDetailHandler(
    ISalesRepository sales,
    ICurrentUserService currentUser)
{
    public async Task<Result<SalesDetailDto>> HandleAsync(GetSalesDetailQuery query, CancellationToken ct)
    {
        var auth = AuthGuard.EnsureAuthenticated(currentUser);
        if (auth.IsFailure) return auth.Error;

        var detail = await sales.GetDetailByIdAsync(query.SalesInvoiceId, ct);
        if (detail is null)
        {
            return Error.NotFound("Sales.NotFound", "Sales invoice was not found.");
        }

        return detail;
    }
}

public sealed record ExportSalesInvoicePdfCommand(
    Guid SalesInvoiceId,
    string OutputPath,
    AppLanguage Language);

public sealed class ExportSalesInvoicePdfHandler(
    ISalesRepository sales,
    ISettingsRepository settingsRepository,
    IInvoicePdfService pdfService,
    ICurrentUserService currentUser,
    IAppMetrics metrics,
    ILogger<ExportSalesInvoicePdfHandler> logger)
{
    public async Task<Result<string>> HandleAsync(ExportSalesInvoicePdfCommand command, CancellationToken ct)
    {
        var sw = Stopwatch.StartNew();
        var auth = AuthGuard.EnsureAuthenticated(currentUser);
        if (auth.IsFailure) return auth.Error;

        if (string.IsNullOrWhiteSpace(command.OutputPath))
        {
            return Error.Validation("Pdf.OutputPathRequired", "Output PDF file path is required.");
        }

        var detail = await sales.GetDetailByIdAsync(command.SalesInvoiceId, ct);
        if (detail is null)
        {
            return Error.NotFound("Sales.NotFound", "Sales invoice was not found.");
        }

        var settings = await settingsRepository.GetAsync(ct);
        var model = new SalesInvoicePdfModel(
            BusinessName: settings?.BusinessName ?? "Mini-Trade",
            BusinessPhone: settings?.Phone,
            BusinessAddress: settings?.Address,
            BusinessTaxNumber: null,
            CurrencySymbol: settings?.CurrencySymbol ?? "$",
            Invoice: detail);

        var result = await pdfService.GenerateSalesInvoicePdfAsync(model, command.OutputPath, command.Language, ct);
        sw.Stop();

        if (result.IsSuccess)
        {
            var langTag = command.Language == AppLanguage.Ar ? "ar" : "en";
            metrics.RecordPdfExport(langTag, "sales_invoice", sw.Elapsed.TotalMilliseconds);
            logger.LogInformation(
                "Exported sales invoice {InvoiceNumber} PDF ({Language}) to {Path}",
                detail.InvoiceNumber,
                langTag,
                result.Value);
        }

        return result;
    }
}
