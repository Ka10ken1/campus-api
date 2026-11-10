using System.Diagnostics.Metrics;
using Hangfire;

namespace CampusApi.Worker.Observability;

public sealed class HangfireMetrics : IDisposable
{
    public const string MeterName = "Campus.Hangfire";

    private readonly Meter _meter = new(MeterName);

    public HangfireMetrics(JobStorage storage)
    {
        _meter.CreateObservableGauge("hangfire.jobs", () => Measure(storage), description: "Hangfire jobs by state");
    }

    private static IEnumerable<Measurement<long>> Measure(JobStorage storage)
    {
        var statistics = storage.GetMonitoringApi().GetStatistics();

        yield return new Measurement<long>(statistics.Failed, new KeyValuePair<string, object?>("state", "failed"));
        yield return new Measurement<long>(statistics.Enqueued, new KeyValuePair<string, object?>("state", "enqueued"));
        yield return new Measurement<long>(statistics.Processing, new KeyValuePair<string, object?>("state", "processing"));
        yield return new Measurement<long>(statistics.Scheduled, new KeyValuePair<string, object?>("state", "scheduled"));
    }

    public void Dispose() => _meter.Dispose();
}
