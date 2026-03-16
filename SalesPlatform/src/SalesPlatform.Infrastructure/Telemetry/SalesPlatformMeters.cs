using System.Diagnostics.Metrics;

namespace SalesPlatform.Infrastructure.Telemetry;

public static class SalesPlatformMeters
{
    public static readonly Meter JobWorkerMeter = new("salesplatform.jobs");
}
