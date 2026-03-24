using System.Diagnostics.Metrics;

namespace SalesPlatform.Infrastructure.Telemetry;

public static class SalesPlatformMeters
{
    public static readonly Meter JobWorkerMeter = new("salesplatform.jobs");

    public static readonly Counter<long> JobsSucceeded = JobWorkerMeter.CreateCounter<long>(
        "hangfire_succeeded_jobs_total"
    );

    public static readonly Counter<long> JobsFailed = JobWorkerMeter.CreateCounter<long>(
        "hangfire_failed_jobs_total"
    );

    public static readonly UpDownCounter<long> JobsEnqueued =
        JobWorkerMeter.CreateUpDownCounter<long>("hangfire_enqueued_jobs");
}
