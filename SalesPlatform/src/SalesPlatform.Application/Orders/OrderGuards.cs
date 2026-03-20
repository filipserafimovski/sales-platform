using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Authorization;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Domain.Entities;
using SalesPlatform.Domain.Enums;

namespace SalesPlatform.Application.Orders
{
    public static class OrderGuards
    {
        public static void EnsureCanCreate(ICurrentUser user, long salesRepId)
        {
            AuthorizationGuard.RequireRole(user, EmployeeRole.Admin, EmployeeRole.SalesRep);

            if (user.EmployeeId != salesRepId)
            {
                throw new ForbiddenException("Cannot create order for another rep's lead");
            }
        }

        public static void EnsureCanDelete(ICurrentUser user)
        {
            AuthorizationGuard.RequireAdmin(user);
        }

        // Delegate tells us whether the order's SalesRep is actually managed by this SalesManager
        public static async Task EnsureCanView(
            ICurrentUser user,
            Order order,
            Func<long, long, CancellationToken, Task<bool>>? isManagedByManager = null,
            CancellationToken cancellationToken = default
        )
        {
            if (user.Role is EmployeeRole.Admin)
            {
                return;
            }

            if (user.Role is EmployeeRole.SalesRep && user.EmployeeId == order.SalesRepId)
            {
                return;
            }

            if (user.Role is EmployeeRole.SalesManager)
            {
                if (isManagedByManager == null)
                {
                    throw new InvalidOperationException(
                        "Manager verification delegate must be provided"
                    );
                }

                if (await isManagedByManager(order.SalesRepId, user.EmployeeId, cancellationToken))
                {
                    return;
                }
            }

            throw new ForbiddenException("You do not have access to this order.");
        }

        public static void EnsureCanViewByCompany(ICurrentUser user)
        {
            AuthorizationGuard.RequireAdmin(user);
        }
    }
}
