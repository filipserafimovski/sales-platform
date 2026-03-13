using Hangfire;
using Hangfire.Dashboard;
using Hangfire.Redis.StackExchange;
using SalesPlatform.Infrastructure.Redis;

namespace SalesPlatform.API.Configuration;

public static class HangfireSetup
{
    public static void AddHangfireServices(this IServiceCollection services)
    {
        var redisConnection = RedisConnectionFactory.Create();

        Console.WriteLine("Redis is ready, starting Hangfire...");
        services.AddHangfire(config =>
            config.UseRedisStorage(
                redisConnection,
                new RedisStorageOptions { Prefix = "hangfire:" }
            )
        );

        services.AddHangfireServer(); // temporary: runs inside API container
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
