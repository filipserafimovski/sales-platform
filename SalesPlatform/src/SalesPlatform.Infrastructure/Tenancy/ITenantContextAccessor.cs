namespace SalesPlatform.Infrastructure.Tenancy;

public interface ITenantContextAccessor
{
    TenantContext? Current { get; set; }
}
