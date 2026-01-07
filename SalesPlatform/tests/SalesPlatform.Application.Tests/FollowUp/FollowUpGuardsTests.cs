using Moq;
using SalesPlatform.Domain.Enums;
using SalesPlatform.Application.FollowUp;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Authorization;
using Entities = SalesPlatform.Domain.Entities;

namespace SalesPlatform.Application.Tests.FollowUp;

[TestFixture]
public class FollowUpGuardsTests
{
    [Test]
    public void EnsureCanCreate_Allows_SalesRep()
    {
        var user = MockUser(EmployeeRole.SalesRep);

        Assert.DoesNotThrow(() =>
            FollowUpGuards.EnsureCanCreate(user));
    }

    [Test]
    public void EnsureCanCreate_Allows_Admin()
    {
        var user = MockUser(EmployeeRole.Admin);

        Assert.DoesNotThrow(() =>
            FollowUpGuards.EnsureCanCreate(user));
    }

    [Test]
    public void EnsureCanCreate_Denies_Manager()
    {
        var user = MockUser(EmployeeRole.SalesManager);

        Assert.Throws<ForbiddenException>(() =>
            FollowUpGuards.EnsureCanCreate(user));
    }

    [Test]
    public void EnsureCanView_Allows_Admin()
    {
        var user = MockUser(EmployeeRole.Admin);
        var followUp = FollowUpAssignedTo(99);

        Assert.DoesNotThrow(() =>
            FollowUpGuards.EnsureCanViewOrUpdate(user, followUp));
    }

    [Test]
    public void EnsureCanView_Allows_Manager()
    {
        var user = MockUser(EmployeeRole.SalesManager);
        var followUp = FollowUpAssignedTo(99);

        Assert.DoesNotThrow(() =>
            FollowUpGuards.EnsureCanViewOrUpdate(user, followUp));
    }

    [Test]
    public void EnsureCanView_Allows_Assigned_SalesRep()
    {
        var user = MockUser(EmployeeRole.SalesRep, 5);
        var followUp = FollowUpAssignedTo(5);

        Assert.DoesNotThrow(() =>
            FollowUpGuards.EnsureCanViewOrUpdate(user, followUp));
    }

    [Test]
    public void EnsureCanView_Denies_Other_SalesRep()
    {
        var user = MockUser(EmployeeRole.SalesRep, 5);
        var followUp = FollowUpAssignedTo(6);

        Assert.Throws<ForbiddenException>(() =>
            FollowUpGuards.EnsureCanViewOrUpdate(user, followUp));
    }

    [Test]
    public void EnsureCanViewPendingFor_Allows_Admin()
    {
        var user = MockUser(EmployeeRole.Admin);

        Assert.DoesNotThrow(() =>
            FollowUpGuards.EnsureCanViewPendingFor(user, 10));
    }

    [Test]
    public void EnsureCanViewPendingFor_Allows_Manager()
    {
        var user = MockUser(EmployeeRole.SalesManager);

        Assert.DoesNotThrow(() =>
            FollowUpGuards.EnsureCanViewPendingFor(user, 10));
    }

    [Test]
    public void EnsureCanViewPendingFor_Allows_Self_SalesRep()
    {
        var user = MockUser(EmployeeRole.SalesRep, 7);

        Assert.DoesNotThrow(() =>
            FollowUpGuards.EnsureCanViewPendingFor(user, 7));
    }

    [Test]
    public void EnsureCanViewPendingFor_Denies_Other_SalesRep()
    {
        var user = MockUser(EmployeeRole.SalesRep, 7);

        Assert.Throws<ForbiddenException>(() =>
            FollowUpGuards.EnsureCanViewPendingFor(user, 8));
    }

    [Test]
    public void EnsureCanComplete_Allows_Admin()
    {
        var user = MockUser(EmployeeRole.Admin);
        var followUp = FollowUpAssignedTo(5);

        Assert.DoesNotThrow(() =>
            FollowUpGuards.EnsureCanComplete(user, followUp));
    }

    [Test]
    public void EnsureCanComplete_Allows_Assigned_SalesRep()
    {
        var user = MockUser(EmployeeRole.SalesRep, 5);
        var followUp = FollowUpAssignedTo(5);

        Assert.DoesNotThrow(() =>
            FollowUpGuards.EnsureCanComplete(user, followUp));
    }

    [Test]
    public void EnsureCanComplete_Denies_Manager()
    {
        var user = MockUser(EmployeeRole.SalesManager);
        var followUp = FollowUpAssignedTo(5);

        Assert.Throws<ForbiddenException>(() =>
            FollowUpGuards.EnsureCanComplete(user, followUp));
    }

    [Test]
    public void EnsureCanComplete_Denies_Other_SalesRep()
    {
        var user = MockUser(EmployeeRole.SalesRep, 5);
        var followUp = FollowUpAssignedTo(6);

        Assert.Throws<ForbiddenException>(() =>
            FollowUpGuards.EnsureCanComplete(user, followUp));
    }

    [Test]
    public void EnsureCanDelete_Allows_Admin()
    {
        var user = MockUser(EmployeeRole.Admin);

        Assert.DoesNotThrow(() =>
            FollowUpGuards.EnsureCanDelete(user));
    }

    [Test]
    public void EnsureCanDelete_Denies_Non_Admin()
    {
        var user = MockUser(EmployeeRole.SalesRep);

        Assert.Throws<ForbiddenException>(() =>
            FollowUpGuards.EnsureCanDelete(user));
    }

    [Test]
    public void EnsureCanViewHistory_Allows_Admin()
    {
        var user = MockUser(EmployeeRole.Admin, 1);

        Assert.DoesNotThrow(() =>
            FollowUpGuards.EnsureCanViewFollowUpHistoryFor(user, 999));
    }

    [Test]
    public void EnsureCanViewHistory_Allows_SalesManager()
    {
        var user = MockUser(EmployeeRole.SalesManager, 2);

        Assert.DoesNotThrow(() =>
            FollowUpGuards.EnsureCanViewFollowUpHistoryFor(user, 999));
    }

    [Test]
    public void EnsureCanViewHistory_Allows_Assigned_SalesRep()
    {
        var user = MockUser(EmployeeRole.SalesRep, 5);

        Assert.DoesNotThrow(() =>
            FollowUpGuards.EnsureCanViewFollowUpHistoryFor(user, 5));
    }

    [Test]
    public void EnsureCanViewHistory_Denies_Unassigned_SalesRep()
    {
        var user = MockUser(EmployeeRole.SalesRep, 3);

        Assert.Throws<ForbiddenException>(() =>
            FollowUpGuards.EnsureCanViewFollowUpHistoryFor(user, 7));
    }

    private static ICurrentUser MockUser(EmployeeRole role, long employeeId = 1)
    {
        var mock = new Mock<ICurrentUser>();
        mock.SetupGet(x => x.Role).Returns(role);
        mock.SetupGet(x => x.EmployeeId).Returns(employeeId);
        return mock.Object;
    }

    private static Entities.FollowUp FollowUpAssignedTo(long employeeId)
        => new()
        {
            AssignedTo = employeeId
        };
}