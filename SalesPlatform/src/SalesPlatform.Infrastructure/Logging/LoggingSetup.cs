using Microsoft.Extensions.Hosting;
using Serilog;
using Serilog.Sinks.Network;

namespace SalesPlatform.Infrastructure.Logging;

public static class LoggingSetup
{
    public static IHostBuilder ConfigureSalesPlatformLogging(this IHostBuilder hostBuilder)
    {
        hostBuilder.UseSerilog(
            (_, _, config) =>
            {
                config
                    .Enrich.FromLogContext()
                    .Enrich.WithEnvironmentName()
                    .Enrich.WithThreadId()
                    .Filter.ByExcluding(logEvent =>
                        logEvent.Properties.ContainsKey("RequestPath")
                        && logEvent.Properties["RequestPath"].ToString().Contains("/metrics")
                    )
                    .WriteTo.Console();

                var logstashHost = Environment.GetEnvironmentVariable("LOGSTASH_HOST");

                if (string.IsNullOrEmpty(logstashHost))
                {
                    return;
                }

                var uri = $"tcp://{logstashHost}:5044";
                config.WriteTo.TCPSink(uri);
            }
        );

        return hostBuilder;
    }
}
