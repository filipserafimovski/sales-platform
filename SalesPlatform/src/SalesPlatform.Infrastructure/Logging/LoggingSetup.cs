using Microsoft.Extensions.Hosting;
using Serilog;
using Serilog.Formatting.Json;
using Serilog.Sinks.Network;

namespace SalesPlatform.Infrastructure.Logging;

public static class LoggingSetup
{
    public static IHostBuilder ConfigureSalesPlatformLogging(
        this IHostBuilder hostBuilder,
        string serviceName
    )
    {
        hostBuilder.UseSerilog(
            (_, _, config) =>
            {
                var jsonFormatter = new JsonFormatter(renderMessage: true);

                config
                    .Enrich.FromLogContext()
                    .Enrich.WithProperty("service", serviceName)
                    .Enrich.WithEnvironmentName()
                    .Enrich.WithThreadId()
                    .Filter.ByExcluding(logEvent =>
                        logEvent.Properties.ContainsKey("RequestPath")
                        && logEvent.Properties["RequestPath"].ToString().Contains("/metrics")
                    )
                    .WriteTo.Console(jsonFormatter);

                var logstashHost = Environment.GetEnvironmentVariable("LOGSTASH_HOST");

                if (string.IsNullOrEmpty(logstashHost))
                {
                    return;
                }

                var uri = $"tcp://{logstashHost}:5044";
                config.WriteTo.TCPSink(uri, jsonFormatter);
            }
        );

        return hostBuilder;
    }
}
