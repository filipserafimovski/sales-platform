using SalesPlatform.Application.Abstractions.Auth;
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

            if (user.Role == EmployeeRole.Admin)
            {
                return;
            }

            if (user.EmployeeId != salesRepId)
            {
                throw new ForbiddenException("Cannot create order for another rep's lead");
            }
        }

        public static void EnsureCanDelete(ICurrentUser user)
        {
            AuthorizationGuard.RequireAdmin(user);
        }

        public static void EnsureCanToggleLock(ICurrentUser user, Order order)
        {
            switch (user.Role)
            {
                case EmployeeRole.Admin:
                case EmployeeRole.SalesRep when user.EmployeeId == order.SalesRepId:
                    return;
                default:
                    throw new ForbiddenException(
                        "Only the order owner or an admin can lock or unlock this order."
                    );
            }
        }

        public static void EnsureCanMutateOrderItems(ICurrentUser user, Order order)
        {
            switch (user.Role)
            {
                case EmployeeRole.Admin:
                case EmployeeRole.SalesRep when user.EmployeeId == order.SalesRepId:
                    return;
                default:
                    throw new ForbiddenException(
                        "Only the order owner or an admin can change order line items."
                    );
            }
        }

        // Delegate tells us whether the order's SalesRep is actually managed by this SalesManager
        public static async Task EnsureCanView(
            ICurrentUser user,
            Order order,
            Func<long, long, CancellationToken, Task<bool>>? isManagedByManager = null,
            CancellationToken cancellationToken = default
        )
        {
            switch (user.Role)
            {
                case EmployeeRole.Admin:
                case EmployeeRole.SalesRep when user.EmployeeId == order.SalesRepId:
                    return;
                case EmployeeRole.SalesManager when isManagedByManager == null:
                    throw new InvalidOperationException(
                        "Manager verification delegate must be provided"
                    );
                case EmployeeRole.SalesManager
                    when await isManagedByManager(
                        order.SalesRepId,
                        user.EmployeeId,
                        cancellationToken
                    ):
                    return;
                default:
                    throw new ForbiddenException("You do not have access to this order.");
            }
        }

        public static void EnsureCanViewByCompany(ICurrentUser user)
        {
            AuthorizationGuard.RequireAdmin(user);
        }

        public static async Task EnsureCanViewSalesRepScope(
            ICurrentUser user,
            long salesRepId,
            Func<long, long, CancellationToken, Task<bool>> isManagedByManager,
            CancellationToken cancellationToken,
            string forbiddenMessage
        )
        {
            switch (user.Role)
            {
                case EmployeeRole.Admin:
                case EmployeeRole.SalesRep when user.EmployeeId == salesRepId:
                    return;
                case EmployeeRole.SalesManager
                    when await isManagedByManager(salesRepId, user.EmployeeId, cancellationToken):
                    return;
                default:
                    throw new ForbiddenException(forbiddenMessage);
            }
        }

        public static void EnsureCanViewManagerScope(
            ICurrentUser user,
            long managerId,
            string forbiddenMessage
        )
        {
            switch (user.Role)
            {
                case EmployeeRole.Admin:
                case EmployeeRole.SalesManager when user.EmployeeId == managerId:
                    return;
                default:
                    throw new ForbiddenException(forbiddenMessage);
            }
        }
    }
}
