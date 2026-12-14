using MiniTrade.Application.DTOs;

namespace MiniTrade.Application.Abstractions.Diagnostics;

public interface IAppHealthService
{
    Task<SystemHealthDto> CheckHealthAsync(CancellationToken ct);
}

public interface IAppMetrics
{
    void RecordLoginAttempt(bool success);
    void RecordTransactionPosted(string type, double elapsedMs);
    void RecordPdfExport(string language, string docType, double elapsedMs);
    void RecordBackupOperation(string operation, bool success);
    void RecordUnhandledException();
}
