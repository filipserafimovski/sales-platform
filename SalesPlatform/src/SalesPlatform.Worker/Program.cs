using Hangfire;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using SalesPlatform.Application;
using SalesPlatform.Application.Abstractions.Auth;
using SalesPlatform.Application.Common;
using SalesPlatform.Infrastructure;
using SalesPlatform.Infrastructure.Identity;
using SalesPlatform.Infrastructure.Jobs;
using SalesPlatform.Infrastructure.Logging;
using SalesPlatform.Infrastructure.Telemetry;

namespace SalesPlatform.Worker;

public static class Program
{
    public static Task Main(string[] args)
    {
        SetConsoleTitle();

        var host = CreateHostBuilder(args).Build();
        return host.RunAsync();
    }

    private static IHostBuilder CreateHostBuilder(string[] args)
    {
        return Host.CreateDefaultBuilder(args)
            .ConfigureSalesPlatformLogging(serviceName: "salesplatform-worker")
            .ConfigureServices(ConfigureServices)
            .ConfigureWebHostDefaults(ConfigureWebHost);
    }

    private static void ConfigureServices(HostBuilderContext _, IServiceCollection services)
    {
        services.AddScoped<ICurrentUser, SystemCurrentUser>();

        services.AddInfrastructure();
        services.AddApplication();
        services.AddHealthChecks();

        var redisConnection = services.AddHangfireServices();
        services.AddHangfireServer();

        services.AddTelemetry(
            serviceName: "salesplatform-worker",
            redisConnection: redisConnection
        );
    }

    private static void ConfigureWebHost(IWebHostBuilder webBuilder)
    {
        var prometheusPort = EnvironmentSettings.GetString("PROMETHEUS_PORT", "9184");

        webBuilder
            .Configure(app =>
            {
                app.UseRouting();
                app.UseEndpoints(endpoints =>
                {
                    endpoints.MapHealthChecks("/health");
                    endpoints.MapPrometheusScrapingEndpoint("/metrics");
                });
            })
            .UseUrls($"http://0.0.0.0:{prometheusPort}");
    }

    private static void SetConsoleTitle()
    {
#if DEBUG
        Console.Title = "SalesPlatform.Worker";
#endif
    }
}
