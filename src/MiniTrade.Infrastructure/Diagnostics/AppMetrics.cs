using System.Diagnostics;
using System.Diagnostics.Metrics;
using MiniTrade.Application.Abstractions.Diagnostics;

namespace MiniTrade.Infrastructure.Diagnostics;

internal sealed class AppMetrics : IAppMetrics, IDisposable
{
    public const string MeterName = "MiniTrade.App";

    private readonly Meter _meter = new(MeterName, "1.0.0");
    private readonly Counter<long> _transactionsPosted;
    private readonly Histogram<double> _transactionDuration;
    private readonly Counter<long> _loginAttempts;
    private readonly Histogram<double> _pdfExportDuration;
    private readonly Counter<long> _backupOperations;
    private readonly Counter<long> _unhandledExceptions;

    public AppMetrics()
    {
        _transactionsPosted = _meter.CreateCounter<long>("minitrade.transactions.posted");
        _transactionDuration = _meter.CreateHistogram<double>("minitrade.transactions.duration", "ms");
        _loginAttempts = _meter.CreateCounter<long>("minitrade.auth.login_attempts");
        _pdfExportDuration = _meter.CreateHistogram<double>("minitrade.pdf.export.duration", "ms");
        _backupOperations = _meter.CreateCounter<long>("minitrade.backup.operations");
        _unhandledExceptions = _meter.CreateCounter<long>("minitrade.app.unhandled_exceptions");
    }

    public void RecordLoginAttempt(bool success)
    {
        _loginAttempts.Add(1, new TagList { { "outcome", success ? "success" : "failure" } });
    }

    public void RecordTransactionPosted(string type, double elapsedMs)
    {
        var tags = new TagList { { "type", type } };
        _transactionsPosted.Add(1, tags);
        _transactionDuration.Record(elapsedMs, tags);
    }

    public void RecordPdfExport(string language, string docType, double elapsedMs)
    {
        _pdfExportDuration.Record(
            elapsedMs,
            new TagList { { "language", language }, { "doc_type", docType } });
    }

    public void RecordBackupOperation(string operation, bool success)
    {
        _backupOperations.Add(
            1,
            new TagList
            {
                { "operation", operation },
                { "outcome", success ? "success" : "failure" }
            });
    }

    public void RecordUnhandledException()
    {
        _unhandledExceptions.Add(1);
    }

    public void Dispose() => _meter.Dispose();
}
