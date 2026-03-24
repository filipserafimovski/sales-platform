using Microsoft.Extensions.DependencyInjection;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using SalesPlatform.Application.Abstractions;
using StackExchange.Redis;

namespace SalesPlatform.Infrastructure.Telemetry;

public static class OpenTelemetrySetup
{
    public static void AddTelemetry(
        this IServiceCollection services,
        string serviceName,
        string serviceVersion = "1.0",
        ConnectionMultiplexer? redisConnection = null
    )
    {
        var jaegerHost = Environment.GetEnvironmentVariable("JAEGER_HOST") ?? "localhost";
        var jaegerPort = int.TryParse(
            Environment.GetEnvironmentVariable("JAEGER_PORT"),
            out var port
        )
            ? port
            : 6831;

        Console.WriteLine($"Jaeger exporter configured: {jaegerHost}:{jaegerPort}");

        services
            .AddOpenTelemetry()
            .WithTracing(tracerProviderBuilder =>
            {
                tracerProviderBuilder
                    .SetResourceBuilder(
                        ResourceBuilder.CreateDefault().AddService(serviceName, serviceVersion)
                    )
                    .InstrumentCommonServiceTraces();

                if (redisConnection is not null)
                {
                    tracerProviderBuilder.AddRedisInstrumentation(redisConnection);
                }

                tracerProviderBuilder.AddJaegerExporter(opt =>
                {
                    opt.AgentHost = jaegerHost;
                    opt.AgentPort = jaegerPort;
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

        services.AddSingleton<IJobMetrics, JobMetrics>();
    }
}
