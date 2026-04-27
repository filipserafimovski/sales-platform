namespace SalesPlatform.Infrastructure.Tenancy;

public sealed class TenantContextAccessor : ITenantContextAccessor
{
    private static readonly AsyncLocal<TenantContextHolder> Holder = new();

    public TenantContext? Current
    {
        get => Holder.Value?.Context;
        set
        {
            if (Holder.Value is not null)
            {
                Holder.Value.Context = null;
            }

            if (value is not null)
            {
                Holder.Value = new TenantContextHolder { Context = value };
            }
        }
    }

    private sealed class TenantContextHolder
    {
        public TenantContext? Context;
    }
}
