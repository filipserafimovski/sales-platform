using SalesPlatform.Application.Abstractions.Auth;
using SalesPlatform.Application.Authorization;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Domain.Entities;
using SalesPlatform.Domain.Enums;

namespace SalesPlatform.Application.Employees
{
    public static class EmployeeGuards
    {
        public static void EnsureCanCreate(ICurrentUser user)
        {
            AuthorizationGuard.RequireAdmin(user);
        }

        public static void EnsureCanRead(ICurrentUser user, Employee employee)
        {
            if (employee.Id == user.EmployeeId)
            {
                return;
            }

            switch (user.Role)
            {
                case EmployeeRole.Admin:
                case EmployeeRole.SalesManager when employee.ManagerId == user.EmployeeId:
                    return;
                case EmployeeRole.SalesRep:
                default:
                    throw new ForbiddenException("You do not have access to this employee.");
            }
        }

        /// <summary>
        /// Guards access to the "employees list" use case.
        /// Does NOT decide scope.
        /// </summary>
        public static void EnsureCanAccessList(ICurrentUser user)
        {
            if (user.Role is (EmployeeRole.Admin or EmployeeRole.SalesManager))
            {
                return;
            }

            throw new ForbiddenException("You do not have access to employees.");
        }

        public static void EnsureCanUpdate(ICurrentUser user)
        {
            AuthorizationGuard.RequireAdmin(user);
        }

        public static async Task EnsureCanAssignProduct(
            ICurrentUser user,
            Employee employee,
            Func<long, long, CancellationToken, Task<bool>> isManagedByDelegate,
            CancellationToken cancellationToken
        )
        {
            if (user.Role is EmployeeRole.SalesManager)
            {
                if (await isManagedByDelegate(employee.Id, user.EmployeeId, cancellationToken))
                {
                    return;
                }

                throw new ForbiddenException(
                    "You can only assign products to your direct reports."
                );
            }

            EnsureCanUpdate(user);
        }

        public static void EnsureCanDelete(ICurrentUser user)
        {
            AuthorizationGuard.RequireAdmin(user);
        }
    }
}
