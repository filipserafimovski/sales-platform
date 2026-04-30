using SalesPlatform.Application.Abstractions.Auth;
using SalesPlatform.Application.Authorization;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Domain.Entities;
using SalesPlatform.Domain.Enums;

namespace SalesPlatform.Application.FollowUps;

public static class FollowUpGuards
{
    public static void EnsureCanCreate(ICurrentUser user)
    {
        AuthorizationGuard.RequireRole(user, EmployeeRole.SalesRep, EmployeeRole.Admin);
    }

    public static void EnsureCanView(ICurrentUser user, FollowUp followUp)
    {
        switch (user.Role)
        {
            case EmployeeRole.Admin:
            case EmployeeRole.SalesRep when followUp.AssignedTo == user.EmployeeId:
                return;
            default:
                throw new ForbiddenException("You do not have access to this follow-up.");
        }
    }

    public static async Task EnsureCanView(
        ICurrentUser user,
        FollowUp followUp,
        Func<long, long, CancellationToken, Task<bool>> isManagedByDelegate,
        CancellationToken cancellationToken
    )
    {
        if (
            user.Role == EmployeeRole.SalesManager
            && await isManagedByDelegate(followUp.AssignedTo, user.EmployeeId, cancellationToken)
        )
        {
            return;
        }

        EnsureCanView(user, followUp);
    }

    public static void EnsureCanUpdate(ICurrentUser user, FollowUp followUp)
    {
        switch (user.Role)
        {
            case EmployeeRole.Admin:
            case EmployeeRole.SalesRep when followUp.AssignedTo == user.EmployeeId:
                return;
            default:
                throw new ForbiddenException("You do not have access to this follow-up.");
        }
    }

    public static async Task EnsureCanUpdate(
        ICurrentUser user,
        FollowUp followUp,
        Func<long, long, CancellationToken, Task<bool>> isManagedByDelegate,
        CancellationToken cancellationToken
    )
    {
        if (
            user.Role == EmployeeRole.SalesManager
            && await isManagedByDelegate(followUp.AssignedTo, user.EmployeeId, cancellationToken)
        )
        {
            return;
        }

        EnsureCanUpdate(user, followUp);
    }

    public static void EnsureCanViewPendingFor(ICurrentUser user, long employeeId)
    {
        switch (user.Role)
        {
            case EmployeeRole.Admin:
            case EmployeeRole.SalesRep when user.EmployeeId == employeeId:
                return;
            default:
                throw new ForbiddenException(
                    "You cannot view pending follow-ups for this employee."
                );
        }
    }

    public static async Task EnsureCanViewPendingFor(
        ICurrentUser user,
        long employeeId,
        Func<long, long, CancellationToken, Task<bool>> isManagedByDelegate,
        CancellationToken cancellationToken
    )
    {
        if (
            user.Role == EmployeeRole.SalesManager
            && await isManagedByDelegate(employeeId, user.EmployeeId, cancellationToken)
        )
        {
            return;
        }

        EnsureCanViewPendingFor(user, employeeId);
    }

    public static void EnsureCanViewFollowUpHistoryFor(ICurrentUser user, long employeeId)
    {
        // Same logic, avoid duplication
        EnsureCanViewPendingFor(user, employeeId);
    }

    public static async Task EnsureCanViewFollowUpHistoryFor(
        ICurrentUser user,
        long employeeId,
        Func<long, long, CancellationToken, Task<bool>> isManagedByDelegate,
        CancellationToken cancellationToken
    )
    {
        await EnsureCanViewPendingFor(user, employeeId, isManagedByDelegate, cancellationToken);
    }

    public static void EnsureCanComplete(ICurrentUser user, FollowUp followUp)
    {
        switch (user.Role)
        {
            case EmployeeRole.Admin:
            case EmployeeRole.SalesRep when followUp.AssignedTo == user.EmployeeId:
                return;
            case EmployeeRole.SalesManager:
            default:
                throw new ForbiddenException("You cannot complete this follow-up.");
        }
    }

    public static void EnsureCanDelete(ICurrentUser user, FollowUp followUp, Lead lead)
    {
        switch (user.Role)
        {
            case EmployeeRole.Admin:
            case EmployeeRole.SalesRep
                when user.EmployeeId == followUp.AssignedTo || user.EmployeeId == lead.SalesRepId:
                return;
            default:
                throw new ForbiddenException("You cannot delete this follow-up.");
        }
    }
}
