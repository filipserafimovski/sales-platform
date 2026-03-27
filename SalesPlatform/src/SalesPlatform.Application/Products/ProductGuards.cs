using SalesPlatform.Application.Abstractions.Auth;
using SalesPlatform.Application.Authorization;

namespace SalesPlatform.Application.Products;

public static class ProductGuards
{
    public static void EnsureCanCreate(ICurrentUser user)
    {
        AuthorizationGuard.RequireAdmin(user);
    }

    public static void EnsureCanUpdate(ICurrentUser user)
    {
        AuthorizationGuard.RequireAdmin(user);
    }

    public static void EnsureCanDelete(ICurrentUser user)
    {
        AuthorizationGuard.RequireAdmin(user);
    }
}
