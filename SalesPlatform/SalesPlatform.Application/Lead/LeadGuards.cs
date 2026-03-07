using SalesPlatform.Domain.Enums;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Authorization;
using SalesPlatform.Application.Exceptions;
using Entities = SalesPlatform.Domain.Entities;

namespace SalesPlatform.Application.Lead;

public static class LeadGuards
{
    public static void EnsureCanCreate(ICurrentUser user)
    {
        AuthorizationGuard.RequireRole(user, EmployeeRole.SalesRep, EmployeeRole.Admin);
    }

    public static void EnsureCanViewLead(ICurrentUser user, Entities.Lead lead)
    {
        if (user.Role is EmployeeRole.Admin or EmployeeRole.SalesManager)
        {
            return;
        }

        if (
            user.Role is EmployeeRole.SalesRep && 
            user.EmployeeId == lead.SalesRepId
        )
        {
            return;
        }

        throw new ForbiddenException("You do not own this lead.");
    }

    public static void EnsureCanUpdateLeadStatus(ICurrentUser user, Entities.Lead lead)
    {
        // Same logic applies, avoiding duplication
        EnsureCanViewLead(user, lead);
    }

    public static void EnsureCanViewByContact(ICurrentUser user)
    {
        AuthorizationGuard.RequireAdminOrManager(user);
    }

    public static void EnsureCanViewBySalesRep(ICurrentUser user, long salesRepId)
    {
        if (user.Role is EmployeeRole.Admin or EmployeeRole.SalesManager)
        {
            return;
        }

        if (
            user.Role is EmployeeRole.SalesRep &&
            user.EmployeeId == salesRepId
        )
        {
            return;
        }

        throw new ForbiddenException("You cannot view leads for this sales rep.");
    }

    public static void EnsureCanDelete(ICurrentUser user)
    {
        AuthorizationGuard.RequireAdmin(user);
    }
}