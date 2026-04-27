namespace SalesPlatform.Infrastructure.Tenancy;

public sealed record TenantContext(string SessionId, string DatabaseName, string RedisNamespace);
