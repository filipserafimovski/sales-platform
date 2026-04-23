using SalesPlatform.Application.Abstractions.Auth;
using SalesPlatform.Application.Authorization;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Domain.Enums;

namespace SalesPlatform.Application.Analytics;

public static class AnalyticsGuards
{
    // Global analytics:
    // Products, company revenue, industry revenue, global averages, etc.
    // Admin only.
    public static void EnsureCanAccessGlobalAnalytics(ICurrentUser user)
    {
        AuthorizationGuard.RequireAdmin(user);
    }

    // Manager-level analytics:
    // Admin -> unrestricted
    // SalesManager -> only self
    public static void EnsureCanAccessManagerAnalytics(ICurrentUser user, long managerId)
    {
        switch (user.Role)
        {
            case EmployeeRole.Admin:
            case EmployeeRole.SalesManager when user.EmployeeId == managerId:
                return;
            case EmployeeRole.SalesRep:
            default:
                throw new ForbiddenException("You cannot access analytics for this sales manager.");
        }
    }

    public static void EnsureCanAccessManagerScopedAnalytics(ICurrentUser user, long managerId)
    {
        switch (user.Role)
        {
            case EmployeeRole.Admin:
            case EmployeeRole.SalesManager when user.EmployeeId == managerId:
                return;
            case EmployeeRole.SalesRep:
            default:
                throw new ForbiddenException("Insufficient role.");
        }
    }

    // Sales rep analytics:
    // Admin -> unrestricted
    // SalesManager -> only reps belonging to them
    public static async Task EnsureCanAccessEmployeeAnalytics(
        ICurrentUser user,
        long employeeId,
        Func<long, long, CancellationToken, Task<bool>> isManagedByDelegate,
        CancellationToken cancellationToken
    )
    {
        if (user.EmployeeId == employeeId)
        {
            return;
        }

        switch (user.Role)
        {
            case EmployeeRole.Admin:
                return;

            case EmployeeRole.SalesManager:
                if (await isManagedByDelegate(employeeId, user.EmployeeId, cancellationToken))
                {
                    return;
                }

                throw new ForbiddenException("You cannot access analytics for this employee.");

            case EmployeeRole.SalesRep:
            default:
                throw new ForbiddenException("You cannot access analytics for this employee.");
        }
    }

    // Shared entry guard:
    // Only Admin or Manager may enter analytics layer at all.
    public static void EnsureCanAccessAnalytics(ICurrentUser user)
    {
        AuthorizationGuard.RequireRole(user, EmployeeRole.Admin, EmployeeRole.SalesManager);
    }
}
