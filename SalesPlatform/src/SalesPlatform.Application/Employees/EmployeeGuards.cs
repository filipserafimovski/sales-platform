using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Authorization;
using SalesPlatform.Application.Employees.DTOs;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Domain.Enums;

namespace SalesPlatform.Application.Employees
{
    public static class EmployeeGuards
    {
        public static void EnsureCanCreate(ICurrentUser user)
        {
            AuthorizationGuard.RequireAdmin(user);
        }

        public static void EnsureCanRead(ICurrentUser user, EmployeeDto employee)
        {
            if (employee.Id == user.EmployeeId)
            {
                return;
            }

            if (user.Role is EmployeeRole.Admin)
            {
                return;
            }

            if (user.Role is EmployeeRole.SalesManager && employee.ManagerId == user.EmployeeId)
            {
                return;
            }

            throw new ForbiddenException("You do not have access to this employee.");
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

        public static void EnsureCanDelete(ICurrentUser user)
        {
            AuthorizationGuard.RequireAdmin(user);
        }
    }
}
