using SalesPlatform.Application.Abstractions.Observability;

namespace SalesPlatform.Infrastructure.Telemetry;

public class JobMetrics : IJobMetrics
{
    public void JobSucceeded() => SalesPlatformMeters.JobsSucceeded.Add(1);

    public void JobFailed() => SalesPlatformMeters.JobsFailed.Add(1);

    public void JobEnqueued() => SalesPlatformMeters.JobsEnqueued.Add(1);
}
