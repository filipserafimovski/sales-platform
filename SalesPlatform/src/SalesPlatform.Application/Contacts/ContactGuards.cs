using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Authorization;

namespace SalesPlatform.Application.Contacts;

public static class ContactGuards
{
    public static void EnsureCanReadDirectly(ICurrentUser user)
    {
        AuthorizationGuard.RequireAdminOrManager(user);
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
