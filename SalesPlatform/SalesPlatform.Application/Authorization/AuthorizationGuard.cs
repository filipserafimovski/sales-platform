using SalesPlatform.Application.Abstractions;
using SalesPlatform.Domain.Enums;

namespace SalesPlatform.Application.Authorization;

public static class AuthorizationGuard
{
    public static void RequireRole(
        ICurrentUser user,
        params EmployeeRole[] allowedRoles)
    {
        if (allowedRoles.Contains(user.Role))
        {
            return;
        }

        throw new ForbiddenException("Insufficient role.");
    }

    public static void RequireAdminOrManager(ICurrentUser user)
    {
        if (user.Role is (EmployeeRole.Admin or EmployeeRole.SalesManager))
        {
            return;
        }

        throw new ForbiddenException("Admin or Manager required.");
    }

    public static void RequireAdmin(ICurrentUser user)
    {
        if (user.Role is EmployeeRole.Admin)
        {
            return;
        }

        throw new ForbiddenException("Admin required.");
    }
}

public class ForbiddenException(string message = "Forbidden") : Exception(message) { }