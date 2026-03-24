using OpenTelemetry.Metrics;
using OpenTelemetry.Trace;

namespace SalesPlatform.Infrastructure.Telemetry;

public static class OpenTelemetryExtensions
{
    public static void InstrumentCommonServiceMetrics(
        this MeterProviderBuilder meterProviderBuilder
    )
    {
        meterProviderBuilder.AddHttpClientInstrumentation();
        meterProviderBuilder.AddAspNetCoreInstrumentation();
        meterProviderBuilder.AddRuntimeInstrumentation();

        meterProviderBuilder.AddMeter("MySqlConnector");
        meterProviderBuilder.AddMeter(SalesPlatformMeters.JobWorkerMeter.Name);
    }

    public static void InstrumentCommonServiceTraces(
        this TracerProviderBuilder tracerProviderBuilder
    )
    {
        tracerProviderBuilder.AddHttpClientInstrumentation();
        tracerProviderBuilder.AddAspNetCoreInstrumentation(options =>
        {
            options.Filter = context =>
            {
                var path = context.Request.Path.Value;
                return path != null && !path.StartsWith("/metrics");
            };
        });
        tracerProviderBuilder.AddSource("MySqlConnector");
        tracerProviderBuilder.AddSource(SalesPlatformSources.ExternalHttp.Name);
        tracerProviderBuilder.AddSource(SalesPlatformSources.Application.Name);
    }
}
