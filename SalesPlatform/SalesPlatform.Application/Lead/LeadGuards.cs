using SalesPlatform.Domain.Enums;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Authorization;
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
        if (user.Role is EmployeeRole.Admin)
        {
            return;
        }

        if (user.Role is EmployeeRole.SalesManager)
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

    public static void EnsureCanViewBySalesRep(ICurrentUser user)
    {
        AuthorizationGuard.RequireAdminOrManager(user);
    }

    public static void EnsureCanDelete(ICurrentUser user)
    {
        AuthorizationGuard.RequireAdmin(user);
    }
}