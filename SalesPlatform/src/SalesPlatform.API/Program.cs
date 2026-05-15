using System.Threading.RateLimiting;
using Microsoft.AspNetCore.HttpOverrides;
using SalesPlatform.API.Configuration;
using SalesPlatform.Application;
using SalesPlatform.Application.Abstractions.Auth;
using SalesPlatform.Application.Common;
using SalesPlatform.Infrastructure;
using SalesPlatform.Infrastructure.Identity;
using SalesPlatform.Infrastructure.Jobs;
using SalesPlatform.Infrastructure.Logging;
using SalesPlatform.Infrastructure.Serialization;
using SalesPlatform.Infrastructure.Telemetry;

namespace SalesPlatform.API;

public static class Program
{
    public static Task Main(string[] args)
    {
        SetConsoleTitle();

        var builder = CreateBuilder(args);
        var app = BuildApp(builder);

        return app.RunAsync();
    }

    private static WebApplicationBuilder CreateBuilder(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);
        builder.Host.ConfigureSalesPlatformLogging(serviceName: "salesplatform-api");

        builder
            .Services.AddControllers()
            .AddJsonOptions(options =>
            {
                options.JsonSerializerOptions.Converters.Add(new UtcDateTimeJsonConverter());
            });
        builder.Services.AddEndpointsApiExplorer();

        builder.Services.AddInfrastructure().AddApplication();

        builder.Services.AddHttpContextAccessor();
        builder.Services.AddScoped<ICurrentUser, CurrentUser>();

        builder.Services.AddJwtAuthentication();
        builder.Services.AddSwaggerWithJwt();
        builder.Services.AddHealthChecks();

        builder.Services.AddHangfireServices();

        builder.Services.AddTelemetry(serviceName: "salesplatform-api");

        ConfigureForwardedHeaders(builder.Services);
        ConfigureRateLimiting(builder.Services);
        ConfigureCors(builder.Services);

        return builder;
    }

    private static WebApplication BuildApp(WebApplicationBuilder builder)
    {
        var app = builder.Build();

        app.UseMiddleware<Middleware.ApiExceptionMiddleware>();
        app.UseMiddleware<Middleware.TenantResolutionMiddleware>();

        if (app.Environment.IsDevelopment())
        {
            app.UseSwagger();
            app.UseSwaggerUI();
        }

        app.UseForwardedHeaders();
        app.UseRouting();
        app.UseCors();
        app.UseRateLimiter();

        app.UseAuthentication();
        app.UseAuthorization();

        if (ShouldEnableHangfireDashboard(app))
        {
            app.UseHangfireDashboard();
        }

        app.MapControllers().RequireCors("AllowFrontend");
        app.MapHealthChecks("/health");
        app.MapPrometheusScrapingEndpoint("/metrics");

        return app;
    }

    private static void ConfigureForwardedHeaders(IServiceCollection services)
    {
        services.Configure<ForwardedHeadersOptions>(options =>
        {
            options.ForwardedHeaders =
                ForwardedHeaders.XForwardedFor
                | ForwardedHeaders.XForwardedProto
                | ForwardedHeaders.XForwardedHost;
            options.ForwardLimit = 2;

            // Production traffic reaches the API through one local reverse proxy.
            options.KnownIPNetworks.Clear();
            options.KnownProxies.Clear();
        });
    }

    private static void ConfigureRateLimiting(IServiceCollection services)
    {
        services.AddRateLimiter(options =>
        {
            var globalLimitPerMinute = EnvironmentSettings.GetInt(
                "SALESPLATFORM_HTTP_RATE_LIMIT_PER_MINUTE",
                60000
            );
            var loginLimitPerMinute = EnvironmentSettings.GetInt(
                "SALESPLATFORM_LOGIN_RATE_LIMIT_PER_MINUTE",
                20
            );
            var reviewerProvisioningLimitPerMinute = EnvironmentSettings.GetInt(
                "SALESPLATFORM_REVIEWER_PROVISIONING_RATE_LIMIT_PER_MINUTE",
                5
            );

            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.OnRejected = async (context, cancellationToken) =>
            {
                context.HttpContext.Response.ContentType = "application/json";
                await context.HttpContext.Response.WriteAsJsonAsync(
                    new { error = "Too many requests. Please try again later." },
                    cancellationToken
                );
            };

            options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(
                httpContext =>
                {
                    var clientKey = GetClientKey(httpContext);

                    return RateLimitPartition.GetFixedWindowLimiter(
                        clientKey,
                        _ => new FixedWindowRateLimiterOptions
                        {
                            PermitLimit = globalLimitPerMinute,
                            Window = TimeSpan.FromMinutes(1),
                            QueueLimit = 0,
                            AutoReplenishment = true,
                        }
                    );
                }
            );

            options.AddPolicy(
                "auth-login",
                httpContext =>
                {
                    var clientKey = GetClientKey(httpContext);

                    return RateLimitPartition.GetFixedWindowLimiter(
                        $"login:{clientKey}",
                        _ => new FixedWindowRateLimiterOptions
                        {
                            PermitLimit = loginLimitPerMinute,
                            Window = TimeSpan.FromMinutes(1),
                            QueueLimit = 0,
                            AutoReplenishment = true,
                        }
                    );
                }
            );

            options.AddPolicy(
                "reviewer-provisioning",
                httpContext =>
                {
                    var clientKey = GetClientKey(httpContext);

                    return RateLimitPartition.GetFixedWindowLimiter(
                        $"reviewer-provisioning:{clientKey}",
                        _ => new FixedWindowRateLimiterOptions
                        {
                            PermitLimit = reviewerProvisioningLimitPerMinute,
                            Window = TimeSpan.FromMinutes(1),
                            QueueLimit = 0,
                            AutoReplenishment = true,
                        }
                    );
                }
            );
        });
    }

    private static void ConfigureCors(IServiceCollection services)
    {
        services.AddCors(options =>
        {
            var allowedOrigins = EnvironmentSettings.GetCsv(
                "SALESPLATFORM_CORS_ALLOWED_ORIGINS",
                "http://localhost:5173",
                "http://127.0.0.1:5173"
            );

            options.AddPolicy(
                "AllowFrontend",
                policy =>
                {
                    policy
                        .WithOrigins(allowedOrigins)
                        .AllowCredentials()
                        .AllowAnyHeader()
                        .AllowAnyMethod()
                        .WithExposedHeaders(
                            "X-Page",
                            "X-Page-Size",
                            "X-Total-Count",
                            "X-Total-Pages"
                        );
                }
            );
        });
    }

    private static string GetClientKey(HttpContext httpContext) =>
        httpContext.Connection.RemoteIpAddress?.ToString()
        ?? httpContext.Request.Headers.Host.ToString();

    private static bool ShouldEnableHangfireDashboard(WebApplication app) =>
        app.Environment.IsDevelopment()
        || string.Equals(
            Environment.GetEnvironmentVariable("SALESPLATFORM_ENABLE_HANGFIRE_DASHBOARD"),
            "true",
            StringComparison.OrdinalIgnoreCase
        );

    private static void SetConsoleTitle()
    {
#if DEBUG
        Console.Title = "SalesPlatform.API";
#endif
    }
}
