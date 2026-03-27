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

var builder = Host.CreateDefaultBuilder(args)
    .ConfigureSalesPlatformLogging(serviceName: "salesplatform-worker")
    .ConfigureServices(
        (_, services) =>
        {
            services.AddScoped<ICurrentUser, SystemCurrentUser>();

            services.AddInfrastructure();
            services.AddApplication();

            var redisConnection = services.AddHangfireServices();
            services.AddHangfireServer();

            services.AddTelemetry(
                serviceName: "salesplatform-worker",
                redisConnection: redisConnection
            );
        }
    )
    .ConfigureWebHostDefaults(webBuilder =>
    {
        var prometheusPort = Environment.GetEnvironmentVariable("PROMETHEUS_PORT") ?? "9184";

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

builder.Run();
