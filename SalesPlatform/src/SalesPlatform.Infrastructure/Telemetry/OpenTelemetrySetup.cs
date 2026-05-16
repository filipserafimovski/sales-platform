using Microsoft.Extensions.DependencyInjection;
using OpenTelemetry.Exporter;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using SalesPlatform.Application.Abstractions.Observability;

namespace SalesPlatform.Infrastructure.Telemetry;

public static class OpenTelemetrySetup
{
    public static void AddTelemetry(
        this IServiceCollection services,
        string serviceName,
        string serviceVersion = "1.0"
    )
    {
        var otlpEndpoint =
            Environment.GetEnvironmentVariable("OTEL_EXPORTER_OTLP_ENDPOINT")
            ?? "http://localhost:4317";

        Console.WriteLine($"OTLP trace exporter configured: {otlpEndpoint}");

        services
            .AddOpenTelemetry()
            .WithTracing(tracerProviderBuilder =>
            {
                tracerProviderBuilder
                    .SetResourceBuilder(
                        ResourceBuilder.CreateDefault().AddService(serviceName, serviceVersion)
                    )
                    .InstrumentCommonServiceTraces();

                tracerProviderBuilder.AddOtlpExporter(options =>
                {
                    options.Endpoint = new Uri(otlpEndpoint);
                    options.Protocol = OtlpExportProtocol.Grpc;
                });
            })
            .WithMetrics(meterProviderBuilder =>
            {
                meterProviderBuilder
                    .SetResourceBuilder(
                        ResourceBuilder.CreateDefault().AddService(serviceName, serviceVersion)
                    )
                    .InstrumentCommonServiceMetrics();

                meterProviderBuilder.AddPrometheusExporter();
            });

        // Metrics
        services.AddSingleton<IJobMetrics, JobMetrics>();

        // Traces
        services.AddSingleton<IApplicationTracer, ApplicationTracer>();
    }
}
