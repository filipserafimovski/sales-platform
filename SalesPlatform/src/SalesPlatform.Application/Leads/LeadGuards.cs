using SalesPlatform.Application.Abstractions.Auth;
using SalesPlatform.Application.Authorization;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Domain.Entities;
using SalesPlatform.Domain.Enums;

namespace SalesPlatform.Application.Leads;

public static class LeadGuards
{
    public static void EnsureCanCreate(ICurrentUser user)
    {
        AuthorizationGuard.RequireRole(user, EmployeeRole.SalesRep, EmployeeRole.Admin);
    }

    public static void EnsureCanViewLead(ICurrentUser user, Lead lead)
    {
        switch (user.Role)
        {
            case EmployeeRole.Admin:
            case EmployeeRole.SalesRep when user.EmployeeId == lead.SalesRepId:
                return;
            default:
                throw new ForbiddenException("You do not own this lead.");
        }
    }

    public static async Task EnsureCanViewLead(
        ICurrentUser user,
        Lead lead,
        Func<long, long, CancellationToken, Task<bool>> isManagedByDelegate,
        CancellationToken cancellationToken
    )
    {
        if (
            user.Role == EmployeeRole.SalesManager
            && await isManagedByDelegate(lead.SalesRepId, user.EmployeeId, cancellationToken)
        )
        {
            return;
        }

        EnsureCanViewLead(user, lead);
    }

    public static void EnsureCanUpdateLeadStatus(ICurrentUser user, Lead lead)
    {
        // Same logic applies, avoiding duplication
        EnsureCanViewLead(user, lead);
    }

    public static async Task EnsureCanUpdateLeadStatus(
        ICurrentUser user,
        Lead lead,
        Func<long, long, CancellationToken, Task<bool>> isManagedByDelegate,
        CancellationToken cancellationToken
    )
    {
        await EnsureCanViewLead(user, lead, isManagedByDelegate, cancellationToken);
    }

    public static void EnsureCanViewByContact(ICurrentUser user)
    {
        AuthorizationGuard.RequireAdmin(user);
    }

    public static void EnsureCanViewBySalesRep(ICurrentUser user, long salesRepId)
    {
        switch (user.Role)
        {
            case EmployeeRole.Admin:
            case EmployeeRole.SalesRep when user.EmployeeId == salesRepId:
                return;
            default:
                throw new ForbiddenException("You cannot view leads for this sales rep.");
        }
    }

    public static async Task EnsureCanViewBySalesRep(
        ICurrentUser user,
        long salesRepId,
        Func<long, long, CancellationToken, Task<bool>> isManagedByDelegate,
        CancellationToken cancellationToken
    )
    {
        if (
            user.Role == EmployeeRole.SalesManager
            && await isManagedByDelegate(salesRepId, user.EmployeeId, cancellationToken)
        )
        {
            return;
        }

        EnsureCanViewBySalesRep(user, salesRepId);
    }

    public static void EnsureCanDelete(ICurrentUser user)
    {
        AuthorizationGuard.RequireAdmin(user);
    }
}
