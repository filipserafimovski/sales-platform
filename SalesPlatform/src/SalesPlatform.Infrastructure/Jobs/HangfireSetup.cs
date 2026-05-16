using System.Net;
using Hangfire;
using Hangfire.Dashboard;
using Hangfire.Redis.StackExchange;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using SalesPlatform.Domain.Enums;
using StackExchange.Redis;

namespace SalesPlatform.Infrastructure.Jobs;

public static class HangfireSetup
{
    public static void AddHangfireServices(this IServiceCollection services)
    {
        services.AddHangfire(
            (serviceProvider, config) =>
            {
                var redisConnection = serviceProvider.GetRequiredService<ConnectionMultiplexer>();
                var tenantJobFilter = serviceProvider.GetRequiredService<TenantJobFilter>();

                Console.WriteLine("Redis is ready, starting Hangfire...");
                config.UseRedisStorage(
                    redisConnection,
                    new RedisStorageOptions { Prefix = "hangfire:" }
                );
                config.UseFilter(tenantJobFilter);
            }
        );
    }

    public static void UseHangfireDashboard(this IApplicationBuilder app)
    {
        app.UseHangfireDashboard(
            "/hangfire",
            new DashboardOptions { Authorization = [new HangfireDashboardAuthorizationFilter()] }
        );
    }
}

public sealed class HangfireDashboardAuthorizationFilter : IDashboardAuthorizationFilter
{
    public bool Authorize(DashboardContext context)
    {
        var httpContext = context.GetHttpContext();
        if (IsLocalDevelopmentRequest(httpContext))
        {
            return true;
        }

        var user = httpContext.User;

        return user.Identity?.IsAuthenticated == true && user.IsInRole(nameof(EmployeeRole.Admin));
    }

    private static bool IsLocalDevelopmentRequest(HttpContext httpContext)
    {
        var environment = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT");
        if (!string.Equals(environment, "Development", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        var requestHost = httpContext.Request.Host.Host;
        if (!string.Equals(requestHost, "localhost", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        var remoteIp = httpContext.Connection.RemoteIpAddress;
        return remoteIp is null || IPAddress.IsLoopback(remoteIp);
    }
}
