using System.Globalization;
using MiniTrade.Application.Abstractions.Pdf;
using MiniTrade.Application.DTOs;
using MiniTrade.Domain.Common;
using MiniTrade.Domain.Enums;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace MiniTrade.Infrastructure.Pdf;

internal sealed class QuestPdfInvoiceService : IInvoicePdfService
{
    static QuestPdfInvoiceService()
    {
        QuestPDF.Settings.License = LicenseType.Community;
        QuestPDF.Settings.UseSystemFonts = true;
        QuestPDF.Settings.ThrowOnMissingFontFamilies = false;
    }

    public Task<Result<string>> GenerateSalesInvoicePdfAsync(
        SalesInvoicePdfModel model,
        string outputPath,
        AppLanguage language,
        CancellationToken ct)
    {
        return Task.Run<Result<string>>(() =>
        {
            ct.ThrowIfCancellationRequested();

            try
            {
                var fullPath = Path.GetFullPath(outputPath);
                var directory = Path.GetDirectoryName(fullPath);
                if (!string.IsNullOrWhiteSpace(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                var isAr = language == AppLanguage.Ar;
                var labels = isAr ? InvoiceLabels.Arabic : InvoiceLabels.English;
                var inv = model.Invoice;
                var showTax = inv.TaxAmount > 0m;
                var sym = string.IsNullOrWhiteSpace(model.CurrencySymbol) ? "$" : model.CurrencySymbol;
                var culture = CultureInfo.InvariantCulture;

                string FmtMoney(decimal amount) => $"{sym} {amount.ToString("N2", culture)}";
                string FmtQty(decimal qty) => qty.ToString("0.####", culture);

                var document = Document.Create(container =>
                {
                    container.Page(page =>
                    {
                        page.Size(PageSizes.A4);
                        page.Margin(36);
                        page.DefaultTextStyle(x => x
                            .FontFamily("Segoe UI")
                            .FontSize(10)
                            .FontColor(Colors.Grey.Darken4));

                        if (isAr)
                        {
                            page.ContentFromRightToLeft();
                        }
                        else
                        {
                            page.ContentFromLeftToRight();
                        }

                        page.Header().Column(col =>
                        {
                            col.Item().Row(row =>
                            {
                                row.RelativeItem().Column(biz =>
                                {
                                    biz.Item().Text(model.BusinessName)
                                        .FontSize(18).Bold().FontColor(Colors.Blue.Darken3);

                                    if (!string.IsNullOrWhiteSpace(model.BusinessAddress))
                                    {
                                        biz.Item().Text(model.BusinessAddress).FontSize(9).FontColor(Colors.Grey.Darken2);
                                    }

                                    if (!string.IsNullOrWhiteSpace(model.BusinessPhone))
                                    {
                                        biz.Item().Text($"{labels.Phone}: {model.BusinessPhone}").FontSize(9).FontColor(Colors.Grey.Darken2);
                                    }
                                });

                                row.ConstantItem(200).AlignRight().Column(meta =>
                                {
                                    meta.Item().Text(labels.Title)
                                        .FontSize(16).Bold().FontColor(Colors.Grey.Darken4);
                                    meta.Item().Text($"{labels.InvoiceNumber}: {inv.InvoiceNumber}").SemiBold();
                                    meta.Item().Text($"{labels.Date}: {inv.InvoiceDateUtc:yyyy-MM-dd}");
                                    meta.Item().Text($"{labels.Status}: {FormatStatus(inv.Status, isAr)}").SemiBold();
                                });
                            });

                            col.Item().PaddingVertical(10).LineHorizontal(1).LineColor(Colors.Grey.Lighten1);
                        });

                        page.Content().Column(col =>
                        {
                            col.Spacing(14);

                            // Client Box
                            col.Item().Background(Colors.Grey.Lighten4).Border(1).BorderColor(Colors.Grey.Lighten2)
                                .Padding(10).Column(client =>
                                {
                                    client.Item().Text(labels.BillTo).FontSize(9).SemiBold().FontColor(Colors.Grey.Darken2);
                                    client.Item().Text(inv.ClientName).FontSize(12).Bold();
                                    if (!string.IsNullOrWhiteSpace(inv.ClientPhone))
                                    {
                                        client.Item().Text($"{labels.Phone}: {inv.ClientPhone}").FontSize(9);
                                    }
                                    if (!string.IsNullOrWhiteSpace(inv.ClientAddress))
                                    {
                                        client.Item().Text(inv.ClientAddress).FontSize(9);
                                    }
                                });

                            // Line Items Table
                            col.Item().Table(table =>
                            {
                                table.ColumnsDefinition(columns =>
                                {
                                    columns.ConstantColumn(28);   // #
                                    columns.RelativeColumn(3.5f); // Item
                                    columns.RelativeColumn(1.1f); // Qty
                                    columns.RelativeColumn(1.4f); // Unit Price
                                    if (showTax)
                                    {
                                        columns.RelativeColumn(1.3f); // VAT
                                    }
                                    columns.RelativeColumn(1.5f); // Line Total
                                });

                                table.Header(header =>
                                {
                                    header.Cell().Element(HeaderCell).Text("#");
                                    header.Cell().Element(HeaderCell).Text(labels.Item);
                                    header.Cell().Element(HeaderCell).AlignRight().Text(labels.Quantity);
                                    header.Cell().Element(HeaderCell).AlignRight().Text(labels.UnitPrice);
                                    if (showTax)
                                    {
                                        header.Cell().Element(HeaderCell).AlignRight().Text(labels.Tax);
                                    }
                                    header.Cell().Element(HeaderCell).AlignRight().Text(labels.LineTotal);
                                });

                                var index = 1;
                                foreach (var line in inv.Lines)
                                {
                                    var isAlt = index % 2 == 0;
                                    IContainer RowStyle(IContainer c) => c
                                        .Background(isAlt ? Colors.Grey.Lighten5 : Colors.White)
                                        .BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2)
                                        .PaddingVertical(6).PaddingHorizontal(6);

                                    table.Cell().Element(RowStyle).Text(index.ToString(culture));
                                    table.Cell().Element(RowStyle).Column(itemCol =>
                                    {
                                        itemCol.Item().Text(line.ItemName).SemiBold();
                                        itemCol.Item().Text($"{line.ItemSku} ({line.Unit})").FontSize(8).FontColor(Colors.Grey.Darken1);
                                    });
                                    table.Cell().Element(RowStyle).AlignRight().Text(FmtQty(line.Quantity));
                                    table.Cell().Element(RowStyle).AlignRight().Text(FmtMoney(line.UnitPrice));
                                    if (showTax)
                                    {
                                        table.Cell().Element(RowStyle).AlignRight().Text(FmtMoney(line.LineTaxAmount));
                                    }
                                    table.Cell().Element(RowStyle).AlignRight().Text(FmtMoney(line.LineGrossTotal)).SemiBold();
                                    index++;
                                }
                            });

                            // Summary Totals Box
                            col.Item().AlignRight().Width(240).Border(1).BorderColor(Colors.Grey.Lighten2)
                                .Padding(10).Column(totals =>
                                {
                                    totals.Spacing(4);
                                    AddSummaryRow(totals, labels.Subtotal, FmtMoney(inv.Subtotal));
                                    if (showTax)
                                    {
                                        AddSummaryRow(
                                            totals,
                                            $"{labels.Tax} ({inv.TaxRatePercent.ToString("0.##", culture)}%)",
                                            FmtMoney(inv.TaxAmount));
                                    }

                                    totals.Item().PaddingVertical(3).LineHorizontal(1).LineColor(Colors.Grey.Medium);
                                    AddSummaryRow(totals, labels.GrandTotal, FmtMoney(inv.TotalAmount), bold: true, fontSize: 12);
                                    AddSummaryRow(totals, labels.PaidAmount, FmtMoney(inv.PaidAmount));
                                    AddSummaryRow(totals, labels.BalanceDue, FmtMoney(inv.RemainingAmount), bold: true);
                                });

                            if (!string.IsNullOrWhiteSpace(inv.Notes))
                            {
                                col.Item().PaddingTop(6).Column(notes =>
                                {
                                    notes.Item().Text(labels.Notes).FontSize(9).SemiBold().FontColor(Colors.Grey.Darken2);
                                    notes.Item().Text(inv.Notes).FontSize(9);
                                });
                            }
                        });

                        page.Footer().AlignCenter().Text(text =>
                        {
                            text.DefaultTextStyle(s => s.FontSize(8).FontColor(Colors.Grey.Darken1));
                            text.Span(labels.FooterThankYou);
                            text.Span("  |  ");
                            text.CurrentPageNumber();
                            text.Span(" / ");
                            text.TotalPages();
                        });
                    });
                });

                document.GeneratePdf(fullPath);
                return Result.Success(fullPath);
            }
            catch (Exception ex)
            {
                return Error.Unexpected("Pdf.GenerationFailed", $"Failed to generate invoice PDF: {ex.Message}");
            }
        }, ct);
    }

    private static IContainer HeaderCell(IContainer container) => container
        .Background(Colors.Blue.Darken3)
        .PaddingVertical(6)
        .PaddingHorizontal(6)
        .DefaultTextStyle(s => s.SemiBold().FontColor(Colors.White));

    private static void AddSummaryRow(ColumnDescriptor col, string label, string value, bool bold = false, float fontSize = 10)
    {
        col.Item().Row(row =>
        {
            var left = row.RelativeItem().Text(label).FontSize(fontSize);
            var right = row.ConstantItem(110).AlignRight().Text(value).FontSize(fontSize);
            if (bold)
            {
                left.Bold();
                right.Bold();
            }
        });
    }

    private static string FormatStatus(PaymentStatus status, bool isAr) => (status, isAr) switch
    {
        (PaymentStatus.Paid, true) => "مدفوعة",
        (PaymentStatus.Partial, true) => "مدفوعة جزئياً",
        (PaymentStatus.Unpaid, true) => "غير مدفوعة",
        (PaymentStatus.Paid, false) => "Paid",
        (PaymentStatus.Partial, false) => "Partial",
        _ => "Unpaid"
    };

    private sealed record InvoiceLabels(
        string Title,
        string InvoiceNumber,
        string Date,
        string Status,
        string BillTo,
        string Phone,
        string Item,
        string Quantity,
        string UnitPrice,
        string Tax,
        string LineTotal,
        string Subtotal,
        string GrandTotal,
        string PaidAmount,
        string BalanceDue,
        string Notes,
        string FooterThankYou)
    {
        public static readonly InvoiceLabels English = new(
            Title: "SALES INVOICE",
            InvoiceNumber: "Invoice #",
            Date: "Date",
            Status: "Status",
            BillTo: "Bill To",
            Phone: "Phone",
            Item: "Item",
            Quantity: "Qty",
            UnitPrice: "Unit Price",
            Tax: "Tax / VAT",
            LineTotal: "Total",
            Subtotal: "Subtotal",
            GrandTotal: "Grand Total",
            PaidAmount: "Paid",
            BalanceDue: "Balance Due",
            Notes: "Notes",
            FooterThankYou: "Thank you for your business");

        public static readonly InvoiceLabels Arabic = new(
            Title: "فاتورة مبيعات",
            InvoiceNumber: "رقم الفاتورة",
            Date: "التاريخ",
            Status: "الحالة",
            BillTo: "العميل",
            Phone: "الهاتف",
            Item: "الصنف",
            Quantity: "الكمية",
            UnitPrice: "سعر الوحدة",
            Tax: "الضريبة",
            LineTotal: "الإجمالي",
            Subtotal: "المجموع الفرعي",
            GrandTotal: "الإجمالي النهائي",
            PaidAmount: "المدفوع",
            BalanceDue: "المتبقي",
            Notes: "ملاحظات",
            FooterThankYou: "شكراً لتعاملكم معنا");
    }
}
