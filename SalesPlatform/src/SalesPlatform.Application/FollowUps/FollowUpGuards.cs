using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Authorization;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Application.FollowUps.DTOs;
using SalesPlatform.Domain.Entities;
using SalesPlatform.Domain.Enums;

namespace SalesPlatform.Application.FollowUps;

public static class FollowUpGuards
{
    public static void EnsureCanCreate(ICurrentUser user)
    {
        AuthorizationGuard.RequireRole(user, EmployeeRole.SalesRep, EmployeeRole.Admin);
    }

    public static void EnsureCanView(ICurrentUser user, FollowUpDto followUp)
    {
        if (user.Role is (EmployeeRole.Admin or EmployeeRole.SalesManager))
        {
            return;
        }

        if (user.Role is EmployeeRole.SalesRep && followUp.AssignedTo == user.EmployeeId)
        {
            return;
        }

        throw new ForbiddenException("You do not have access to this follow-up.");
    }

    public static void EnsureCanUpdate(ICurrentUser user, FollowUpDto followUp)
    {
        if (user.Role is (EmployeeRole.Admin or EmployeeRole.SalesManager))
        {
            return;
        }

        if (user.Role is EmployeeRole.SalesRep && followUp.AssignedTo == user.EmployeeId)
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

        if (user.Role is EmployeeRole.SalesRep && user.EmployeeId == employeeId)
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

    public static void EnsureCanComplete(ICurrentUser user, FollowUpDto followUp)
    {
        if (user.Role is EmployeeRole.Admin)
        {
            return;
        }

        if (user.Role is EmployeeRole.SalesRep && followUp.AssignedTo == user.EmployeeId)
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
