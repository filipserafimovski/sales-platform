using Hangfire;
using Hangfire.Dashboard;
using Hangfire.Redis.StackExchange;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using SalesPlatform.Infrastructure.Redis;
using StackExchange.Redis;

namespace SalesPlatform.Infrastructure.Jobs;

public static class HangfireSetup
{
    public static ConnectionMultiplexer AddHangfireServices(this IServiceCollection services)
    {
        var redisConnection = RedisConnectionFactory.Create();

        Console.WriteLine("Redis is ready, starting Hangfire...");
        services.AddHangfire(config =>
            config.UseRedisStorage(
                redisConnection,
                new RedisStorageOptions { Prefix = "hangfire:" }
            )
        );

        return redisConnection;
    }

    public static void UseHangfireDashboard(this IApplicationBuilder app)
    {
        app.UseHangfireDashboard(
            "/hangfire",
            new DashboardOptions { Authorization = [new HangfireNoAuthFilter()] }
        );
    }
}

public class HangfireNoAuthFilter : IDashboardAuthorizationFilter
{
    public bool Authorize(DashboardContext context) => true;
}
