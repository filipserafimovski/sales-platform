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

namespace SalesPlatform.Orchestrator;

public static class Program
{
    public static async Task Main(string[] args)
    {
        SetConsoleTitle();

        var host = CreateHostBuilder(args).Build();
        RegisterRecurringJobs(host.Services);

        await host.RunAsync();
    }

    private static IHostBuilder CreateHostBuilder(string[] args)
    {
        return Host.CreateDefaultBuilder(args)
            .ConfigureSalesPlatformLogging(serviceName: "salesplatform-orchestrator")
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
        services.AddTelemetry(
            serviceName: "salesplatform-orchestrator",
            redisConnection: redisConnection
        );
    }

    private static void ConfigureWebHost(IWebHostBuilder webBuilder)
    {
        var prometheusPort = EnvironmentSettings.GetString("PROMETHEUS_PORT", "9185");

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

    private static void RegisterRecurringJobs(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var recurringJobs = scope.ServiceProvider.GetRequiredService<IRecurringJobManager>();
        RecurringJobRegistrar.Register(recurringJobs);
    }

    private static void SetConsoleTitle()
    {
#if DEBUG
        Console.Title = "SalesPlatform.Orchestrator";
#endif
    }
}
