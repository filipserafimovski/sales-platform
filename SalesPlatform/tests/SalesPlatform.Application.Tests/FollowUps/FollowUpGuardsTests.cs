using SalesPlatform.Application.Exceptions;
using SalesPlatform.Application.FollowUps;
using SalesPlatform.Domain.Entities;
using SalesPlatform.Domain.Enums;

namespace SalesPlatform.Application.Tests.FollowUps;

[TestFixture]
public class FollowUpGuardsTests
{
    [Test]
    public void EnsureCanCreate_Allows_SalesRep()
    {
        var user = MockHelpers.MockUser(EmployeeRole.SalesRep);

        Assert.DoesNotThrow(() => FollowUpGuards.EnsureCanCreate(user));
    }

    [Test]
    public void EnsureCanCreate_Allows_Admin()
    {
        var user = MockHelpers.MockUser(EmployeeRole.Admin);

        Assert.DoesNotThrow(() => FollowUpGuards.EnsureCanCreate(user));
    }

    [Test]
    public void EnsureCanCreate_Denies_Manager()
    {
        var user = MockHelpers.MockUser(EmployeeRole.SalesManager);

        Assert.Throws<ForbiddenException>(() => FollowUpGuards.EnsureCanCreate(user));
    }

    [Test]
    public void EnsureCanView_Allows_Admin()
    {
        var user = MockHelpers.MockUser(EmployeeRole.Admin);
        var followUp = FollowUpAssignedTo(99);

        Assert.DoesNotThrow(() => FollowUpGuards.EnsureCanView(user, followUp));
    }

    [Test]
    public void EnsureCanView_Denies_Manager_Without_Handler_Scoping()
    {
        var user = MockHelpers.MockUser(EmployeeRole.SalesManager);
        var followUp = FollowUpAssignedTo(99);

        Assert.Throws<ForbiddenException>(() => FollowUpGuards.EnsureCanView(user, followUp));
    }

    [Test]
    public void EnsureCanView_Allows_Assigned_SalesRep()
    {
        var user = MockHelpers.MockUser(EmployeeRole.SalesRep, 5);
        var followUp = FollowUpAssignedTo(5);

        Assert.DoesNotThrow(() => FollowUpGuards.EnsureCanView(user, followUp));
    }

    [Test]
    public void EnsureCanView_Denies_Other_SalesRep()
    {
        var user = MockHelpers.MockUser(EmployeeRole.SalesRep, 5);
        var followUp = FollowUpAssignedTo(6);

        Assert.Throws<ForbiddenException>(() => FollowUpGuards.EnsureCanView(user, followUp));
    }

    [Test]
    public void EnsureCanUpdate_Allows_Admin()
    {
        var user = MockHelpers.MockUser(EmployeeRole.Admin);
        var followUp = FollowUpAssignedTo(99);

        Assert.DoesNotThrow(() => FollowUpGuards.EnsureCanUpdate(user, followUp));
    }

    [Test]
    public void EnsureCanUpdate_Allows_Assigned_SalesRep()
    {
        var user = MockHelpers.MockUser(EmployeeRole.SalesRep, 5);
        var followUp = FollowUpAssignedTo(5);

        Assert.DoesNotThrow(() => FollowUpGuards.EnsureCanUpdate(user, followUp));
    }

    [Test]
    public void EnsureCanUpdate_Denies_Manager()
    {
        var user = MockHelpers.MockUser(EmployeeRole.SalesManager);
        var followUp = FollowUpAssignedTo(5);

        Assert.Throws<ForbiddenException>(() => FollowUpGuards.EnsureCanUpdate(user, followUp));
    }

    [Test]
    public void EnsureCanViewPendingFor_Allows_Admin()
    {
        var user = MockHelpers.MockUser(EmployeeRole.Admin);

        Assert.DoesNotThrow(() => FollowUpGuards.EnsureCanViewPendingFor(user, 10));
    }

    [Test]
    public void EnsureCanViewPendingFor_Allows_Self_SalesRep()
    {
        var user = MockHelpers.MockUser(EmployeeRole.SalesRep, 7);

        Assert.DoesNotThrow(() => FollowUpGuards.EnsureCanViewPendingFor(user, 7));
    }

    [Test]
    public void EnsureCanViewPendingFor_Denies_Other_SalesRep()
    {
        var user = MockHelpers.MockUser(EmployeeRole.SalesRep, 7);

        Assert.Throws<ForbiddenException>(() => FollowUpGuards.EnsureCanViewPendingFor(user, 8));
    }

    [Test]
    public void EnsureCanComplete_Allows_Admin()
    {
        var user = MockHelpers.MockUser(EmployeeRole.Admin);
        var followUp = FollowUpAssignedTo(5);

        Assert.DoesNotThrow(() => FollowUpGuards.EnsureCanComplete(user, followUp));
    }

    [Test]
    public void EnsureCanComplete_Allows_Assigned_SalesRep()
    {
        var user = MockHelpers.MockUser(EmployeeRole.SalesRep, 5);
        var followUp = FollowUpAssignedTo(5);

        Assert.DoesNotThrow(() => FollowUpGuards.EnsureCanComplete(user, followUp));
    }

    [Test]
    public void EnsureCanComplete_Denies_Manager()
    {
        var user = MockHelpers.MockUser(EmployeeRole.SalesManager);
        var followUp = FollowUpAssignedTo(5);

        Assert.Throws<ForbiddenException>(() => FollowUpGuards.EnsureCanComplete(user, followUp));
    }

    [Test]
    public void EnsureCanComplete_Denies_Other_SalesRep()
    {
        var user = MockHelpers.MockUser(EmployeeRole.SalesRep, 5);
        var followUp = FollowUpAssignedTo(6);

        Assert.Throws<ForbiddenException>(() => FollowUpGuards.EnsureCanComplete(user, followUp));
    }

    [Test]
    public void EnsureCanDelete_Allows_Admin()
    {
        var user = MockHelpers.MockUser(EmployeeRole.Admin);
        var followUp = new FollowUp { AssignedTo = 5, LeadId = 9 };
        var lead = new Lead { Id = 9, SalesRepId = 7 };

        Assert.DoesNotThrow(() => FollowUpGuards.EnsureCanDelete(user, followUp, lead));
    }

    [Test]
    public void EnsureCanDelete_Allows_Assigned_SalesRep()
    {
        var user = MockHelpers.MockUser(EmployeeRole.SalesRep, 5);
        var followUp = new FollowUp { AssignedTo = 5, LeadId = 9 };
        var lead = new Lead { Id = 9, SalesRepId = 7 };

        Assert.DoesNotThrow(() => FollowUpGuards.EnsureCanDelete(user, followUp, lead));
    }

    [Test]
    public void EnsureCanDelete_Allows_LeadOwner()
    {
        var user = MockHelpers.MockUser(EmployeeRole.SalesRep, 7);
        var followUp = new FollowUp { AssignedTo = 5, LeadId = 9 };
        var lead = new Lead { Id = 9, SalesRepId = 7 };

        Assert.DoesNotThrow(() => FollowUpGuards.EnsureCanDelete(user, followUp, lead));
    }

    [Test]
    public void EnsureCanDelete_Denies_Unrelated_User()
    {
        var user = MockHelpers.MockUser(EmployeeRole.SalesRep);
        var followUp = new FollowUp { AssignedTo = 5, LeadId = 9 };
        var lead = new Lead { Id = 9, SalesRepId = 7 };

        Assert.Throws<ForbiddenException>(() =>
            FollowUpGuards.EnsureCanDelete(user, followUp, lead)
        );
    }

    [Test]
    public void EnsureCanViewHistory_Allows_Admin()
    {
        var user = MockHelpers.MockUser(EmployeeRole.Admin);

        Assert.DoesNotThrow(() => FollowUpGuards.EnsureCanViewFollowUpHistoryFor(user, 999));
    }

    [Test]
    public void EnsureCanViewHistory_Allows_Assigned_SalesRep()
    {
        var user = MockHelpers.MockUser(EmployeeRole.SalesRep, 5);

        Assert.DoesNotThrow(() => FollowUpGuards.EnsureCanViewFollowUpHistoryFor(user, 5));
    }

    [Test]
    public void EnsureCanViewHistory_Denies_Unassigned_SalesRep()
    {
        var user = MockHelpers.MockUser(EmployeeRole.SalesRep, 3);

        Assert.Throws<ForbiddenException>(() =>
            FollowUpGuards.EnsureCanViewFollowUpHistoryFor(user, 7)
        );
    }

    private static FollowUp FollowUpAssignedTo(long employeeId) =>
        new() { AssignedTo = employeeId };
}
