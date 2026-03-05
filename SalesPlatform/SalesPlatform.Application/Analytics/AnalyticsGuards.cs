using SalesPlatform.Domain.Enums;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Authorization;
using SalesPlatform.Application.Exceptions;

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
    public static void EnsureCanAccessManagerAnalytics(
        ICurrentUser user,
        long managerId
    )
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

     // Sales rep analytics:
     // Admin -> unrestricted
     // SalesManager -> only reps belonging to them
     public static async Task EnsureCanAccessSalesRepAnalytics(
         ICurrentUser user,
         long requestedSalesRepId,
         Func<long, long, Task<bool>> isManagedByDelegate
     )
     {
         switch (user.Role)
         {
             case EmployeeRole.Admin:
                 return;
             
             case EmployeeRole.SalesManager:
                 if (await isManagedByDelegate(requestedSalesRepId, user.EmployeeId))
                 {
                     return;
                 }
                 
                 throw new ForbiddenException(
                     "You cannot access analytics for this sales rep because they are not on your team."
                 );

             case EmployeeRole.SalesRep:
             default:
                 throw new ForbiddenException("You cannot access analytics for this sales rep.");
         }
     }

     // Shared entry guard:
     // Only Admin or Manager may enter analytics layer at all.
    public static void EnsureCanAccessAnalytics(ICurrentUser user)
    {
        AuthorizationGuard.RequireRole(
            user,
            EmployeeRole.Admin,
            EmployeeRole.SalesManager
        );
    }
}