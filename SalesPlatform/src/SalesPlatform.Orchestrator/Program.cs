using Hangfire;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using SalesPlatform.Application;
using SalesPlatform.Application.Abstractions.Auth;
using SalesPlatform.Infrastructure;
using SalesPlatform.Infrastructure.Identity;
using SalesPlatform.Infrastructure.Jobs;
using SalesPlatform.Infrastructure.Logging;
using SalesPlatform.Infrastructure.Telemetry;
using SalesPlatform.Orchestrator;

var builder = Host.CreateDefaultBuilder(args)
    .ConfigureSalesPlatformLogging(serviceName: "salesplatform-orchestrator")
    .ConfigureServices(
        (_, services) =>
        {
            services.AddScoped<ICurrentUser, SystemCurrentUser>();

            services.AddInfrastructure();
            services.AddApplication();

            var redisConnection = services.AddHangfireServices();

            services.AddTelemetry(
                serviceName: "salesplatform-orchestrator",
                redisConnection: redisConnection
            );
        }
    )
    .ConfigureWebHostDefaults(webBuilder =>
    {
        var prometheusPort = Environment.GetEnvironmentVariable("PROMETHEUS_PORT") ?? "9185";

        webBuilder
            .Configure(app =>
            {
                app.UseRouting();
                app.UseEndpoints(endpoints =>
                {
                    endpoints.MapPrometheusScrapingEndpoint("/metrics");
                });
            })
            .UseUrls($"http://0.0.0.0:{prometheusPort}");
    })
    .Build();

using var scope = builder.Services.CreateScope();
var recurringJobs = scope.ServiceProvider.GetRequiredService<IRecurringJobManager>();
RecurringJobRegistrar.Register(recurringJobs);

builder.Run();
