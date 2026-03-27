using SalesPlatform.Application.Abstractions.Auth;
using SalesPlatform.Application.Authorization;

namespace SalesPlatform.Application.Companies;

public static class CompanyGuards
{
    public static void EnsureCanUpdate(ICurrentUser user)
    {
        AuthorizationGuard.RequireAdmin(user);
    }

    public static void EnsureCanDelete(ICurrentUser user)
    {
        AuthorizationGuard.RequireAdmin(user);
    }
}
