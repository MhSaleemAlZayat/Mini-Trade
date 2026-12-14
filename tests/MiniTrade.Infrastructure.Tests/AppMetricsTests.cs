using System.Diagnostics.Metrics;
using MiniTrade.Infrastructure.Diagnostics;

namespace MiniTrade.Infrastructure.Tests;

public sealed class AppMetricsTests
{
    [Fact]
    public void RecordingMetrics_EmitsExpectedInstruments()
    {
        using var metrics = new AppMetrics();
        var recorded = new List<string>();

        using var listener = new MeterListener
        {
            InstrumentPublished = (instrument, meterListener) =>
            {
                if (instrument.Meter.Name == AppMetrics.MeterName)
                {
                    meterListener.EnableMeasurementEvents(instrument);
                }
            }
        };

        listener.SetMeasurementEventCallback<long>((inst, _, _, _) => recorded.Add(inst.Name));
        listener.SetMeasurementEventCallback<double>((inst, _, _, _) => recorded.Add(inst.Name));
        listener.Start();

        metrics.RecordLoginAttempt(true);
        metrics.RecordTransactionPosted("sale", 12.5);
        metrics.RecordPdfExport("ar", "sale", 45.0);
        metrics.RecordBackupOperation("backup", true);
        metrics.RecordUnhandledException();

        Assert.Contains("minitrade.auth.login_attempts", recorded);
        Assert.Contains("minitrade.transactions.posted", recorded);
        Assert.Contains("minitrade.transactions.duration", recorded);
        Assert.Contains("minitrade.pdf.export.duration", recorded);
        Assert.Contains("minitrade.backup.operations", recorded);
        Assert.Contains("minitrade.app.unhandled_exceptions", recorded);
    }
}
