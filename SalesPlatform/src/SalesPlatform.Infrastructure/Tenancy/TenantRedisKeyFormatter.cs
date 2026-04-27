namespace SalesPlatform.Infrastructure.Tenancy;

public sealed class TenantRedisKeyFormatter(ITenantContextAccessor tenantContextAccessor)
{
    private const string RootPrefix = "salesplatform";
    private const string GlobalNamespace = "global";

    public string Format(string key)
    {
        var currentNamespace = tenantContextAccessor.Current?.RedisNamespace ?? GlobalNamespace;
        return $"{RootPrefix}:{currentNamespace}:{key}";
    }
}
