using SalesPlatform.Domain.Enums;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Authorization;
using SalesPlatform.Application.Exceptions;
using Entities = SalesPlatform.Domain.Entities;

namespace SalesPlatform.Application.FollowUp;

public static class FollowUpGuards
{
    public static void EnsureCanCreate(ICurrentUser user)
    {
        AuthorizationGuard.RequireRole(user, EmployeeRole.SalesRep, EmployeeRole.Admin);
    }

    public static void EnsureCanView(ICurrentUser user, Entities.FollowUp followUp)
    {
        if (user.Role is (EmployeeRole.Admin or EmployeeRole.SalesManager))
        {
            return;
        }

        if (
            user.Role is EmployeeRole.SalesRep && 
            followUp.AssignedTo == user.EmployeeId
        )
        {
            return;
        }

        throw new ForbiddenException("You do not have access to this follow-up.");
    }

    public static void EnsureCanUpdate(ICurrentUser user, Entities.FollowUp followUp)
    {
        if (user.Role is (EmployeeRole.Admin or EmployeeRole.SalesManager))
        {
            return;
        }

        if (
            user.Role is EmployeeRole.SalesRep &&
            followUp.AssignedTo == user.EmployeeId
        )
        {
            return;
        }

        throw new ForbiddenException("You do not have access to this follow-up.");
    }

    public static void EnsureCanViewPendingFor(ICurrentUser user, long employeeId)
    {
        if (user.Role is (EmployeeRole.Admin or EmployeeRole.SalesManager))
        {
            return;
        }

        if (
            user.Role is EmployeeRole.SalesRep && 
            user.EmployeeId == employeeId
        )
        {
            return;
        }

        throw new ForbiddenException("You cannot view pending follow-ups for this employee.");
    }

    public static void EnsureCanViewFollowUpHistoryFor(ICurrentUser user, long employeeId)
    {
        // Same logic, avoid duplication
        EnsureCanViewPendingFor(user, employeeId);
    }

    public static void EnsureCanComplete(ICurrentUser user, Entities.FollowUp followUp)
    {
        if (user.Role is EmployeeRole.Admin)
        {
            return;
        }

        if (
            user.Role is EmployeeRole.SalesRep && 
            followUp.AssignedTo == user.EmployeeId
        )
        {
            return;
        }

        throw new ForbiddenException("You cannot complete this follow-up.");
    }

    public static void EnsureCanDelete(ICurrentUser user)
    {
        AuthorizationGuard.RequireAdmin(user);
    }
}