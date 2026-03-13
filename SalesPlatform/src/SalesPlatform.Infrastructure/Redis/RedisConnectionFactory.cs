using StackExchange.Redis;

namespace SalesPlatform.Infrastructure.Redis;

public static class RedisConnectionFactory
{
    public static ConnectionMultiplexer Create()
    {
        var redisConnection =
            Environment.GetEnvironmentVariable("SALESPLATFORM_REDIS") ?? "localhost:6379";

        var waitTime = 0;

        while (true)
        {
            try
            {
                var mux = ConnectionMultiplexer.Connect(redisConnection);

                if (mux.IsConnected)
                {
                    return mux;
                }
            }
            catch
            {
                // ignore until ready
            }

            Thread.Sleep(1000);
            waitTime++;

            if (waitTime > 30)
            {
                throw new Exception("Redis did not start in 30s");
            }
        }
    }
}
