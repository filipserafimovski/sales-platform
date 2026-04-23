using SalesPlatform.Application.Abstractions.Auth;
using SalesPlatform.Application.Authorization;
using SalesPlatform.Domain.Enums;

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

    public static void EnsureCanUpdatePitch(ICurrentUser user)
    {
        if (user.Role is EmployeeRole.Admin or EmployeeRole.SalesManager)
        {
            return;
        }

        throw new UnauthorizedAccessException("Only admins and managers can update product pitch.");
    }

    public static void EnsureCanDelete(ICurrentUser user)
    {
        AuthorizationGuard.RequireAdmin(user);
    }
}
