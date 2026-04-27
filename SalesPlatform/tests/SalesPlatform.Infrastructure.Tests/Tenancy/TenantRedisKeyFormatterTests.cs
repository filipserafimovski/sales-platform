using SalesPlatform.Infrastructure.Tenancy;

namespace SalesPlatform.Infrastructure.Tests.Tenancy;

public class TenantRedisKeyFormatterTests
{
    [Test]
    public void Format_UsesGlobalNamespace_WhenTenantContextIsMissing()
    {
        var accessor = new TenantContextAccessor();
        var formatter = new TenantRedisKeyFormatter(accessor);

        var key = formatter.Format("products:all");

        Assert.That(key, Is.EqualTo("salesplatform:global:products:all"));
    }

    [Test]
    public void Format_UsesTenantNamespace_WhenTenantContextExists()
    {
        var accessor = new TenantContextAccessor
        {
            Current = new TenantContext("session-1", "tenant_db", "tenant:session-1"),
        };
        var formatter = new TenantRedisKeyFormatter(accessor);

        var key = formatter.Format("lock:monthly-summary");

        Assert.That(key, Is.EqualTo("salesplatform:tenant:session-1:lock:monthly-summary"));
    }
}
