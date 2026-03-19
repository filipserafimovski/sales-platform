using Moq;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Application.Leads;
using SalesPlatform.Application.Leads.DTOs;
using SalesPlatform.Domain.Entities;
using SalesPlatform.Domain.Enums;

namespace SalesPlatform.Application.Tests.Leads;

[TestFixture]
public class LeadGuardsTests
{
    [Test]
    public void EnsureCanCreate_Allows_SalesRep()
    {
        var user = new Mock<ICurrentUser>();
        user.SetupGet(x => x.Role).Returns(EmployeeRole.SalesRep);

        Assert.DoesNotThrow(() => LeadGuards.EnsureCanCreate(user.Object));
    }

    [Test]
    public void EnsureCanCreate_Allows_Admin()
    {
        var user = new Mock<ICurrentUser>();
        user.SetupGet(x => x.Role).Returns(EmployeeRole.Admin);

        Assert.DoesNotThrow(() => LeadGuards.EnsureCanCreate(user.Object));
    }

    [Test]
    public void EnsureCanCreate_Denies_Manager()
    {
        var user = new Mock<ICurrentUser>();
        user.SetupGet(x => x.Role).Returns(EmployeeRole.SalesManager);

        Assert.Throws<ForbiddenException>(() => LeadGuards.EnsureCanCreate(user.Object));
    }

    [Test]
    public void EnsureCanViewLead_Admin_Can_View_Any_Lead()
    {
        var user = new Mock<ICurrentUser>();
        user.SetupGet(x => x.Role).Returns(EmployeeRole.Admin);

        var lead = new Lead()
        {
            Id = 10,
            Status = LeadStatus.Contacted,
            CreatedAt = DateTime.UtcNow,
            SalesRepId = 999,
        };

        Assert.DoesNotThrow(() => LeadGuards.EnsureCanViewLead(user.Object, lead));
    }

    [Test]
    public void EnsureCanViewLead_Manager_Can_View_Any_Lead()
    {
        var user = new Mock<ICurrentUser>();
        user.SetupGet(x => x.Role).Returns(EmployeeRole.SalesManager);

        var lead = new Lead()
        {
            Id = 11,
            Status = LeadStatus.Qualified,
            CreatedAt = DateTime.UtcNow,
            SalesRepId = 999,
        };

        Assert.DoesNotThrow(() => LeadGuards.EnsureCanViewLead(user.Object, lead));
    }

    [Test]
    public void EnsureCanViewLead_SalesRep_Can_View_Own_Lead()
    {
        var user = new Mock<ICurrentUser>();
        user.SetupGet(x => x.Role).Returns(EmployeeRole.SalesRep);
        user.SetupGet(x => x.EmployeeId).Returns(5);

        var lead = new Lead()
        {
            Id = 11,
            Status = LeadStatus.Qualified,
            CreatedAt = DateTime.UtcNow,
            SalesRepId = 5,
        };

        Assert.DoesNotThrow(() => LeadGuards.EnsureCanViewLead(user.Object, lead));
    }

    [Test]
    public void EnsureCanViewLead_SalesRep_Cannot_View_Others_Lead()
    {
        var user = new Mock<ICurrentUser>();
        user.SetupGet(x => x.Role).Returns(EmployeeRole.SalesRep);
        user.SetupGet(x => x.EmployeeId).Returns(5);

        var lead = new Lead()
        {
            Id = 11,
            Status = LeadStatus.Qualified,
            CreatedAt = DateTime.UtcNow,
            SalesRepId = 6,
        };

        Assert.Throws<ForbiddenException>(() => LeadGuards.EnsureCanViewLead(user.Object, lead));
    }

    [Test]
    public void EnsureCanViewByContact_Allows_Admin()
    {
        var user = new Mock<ICurrentUser>();
        user.SetupGet(x => x.Role).Returns(EmployeeRole.Admin);

        Assert.DoesNotThrow(() => LeadGuards.EnsureCanViewByContact(user.Object));
    }

    [Test]
    public void EnsureCanViewByContact_Allows_Manager()
    {
        var user = new Mock<ICurrentUser>();
        user.SetupGet(x => x.Role).Returns(EmployeeRole.SalesManager);

        Assert.DoesNotThrow(() => LeadGuards.EnsureCanViewByContact(user.Object));
    }

    [Test]
    public void EnsureCanViewByContact_Denies_SalesRep()
    {
        var user = new Mock<ICurrentUser>();
        user.SetupGet(x => x.Role).Returns(EmployeeRole.SalesRep);

        Assert.Throws<ForbiddenException>(() => LeadGuards.EnsureCanViewByContact(user.Object));
    }

    [Test]
    public void EnsureCanViewBySalesRep_Allows_Admin()
    {
        var user = new Mock<ICurrentUser>();
        user.SetupGet(x => x.Role).Returns(EmployeeRole.Admin);

        Assert.DoesNotThrow(() => LeadGuards.EnsureCanViewBySalesRep(user.Object, 123));
    }

    [Test]
    public void EnsureCanViewBySalesRep_Allows_Manager()
    {
        var user = new Mock<ICurrentUser>();
        user.SetupGet(x => x.Role).Returns(EmployeeRole.SalesManager);

        Assert.DoesNotThrow(() => LeadGuards.EnsureCanViewBySalesRep(user.Object, 123));
    }

    [Test]
    public void EnsureCanViewBySalesRep_Allows_Self_SalesRep()
    {
        var user = new Mock<ICurrentUser>();
        user.SetupGet(x => x.Role).Returns(EmployeeRole.SalesRep);
        user.SetupGet(x => x.EmployeeId).Returns(42);

        Assert.DoesNotThrow(() => LeadGuards.EnsureCanViewBySalesRep(user.Object, 42));
    }

    [Test]
    public void EnsureCanViewBySalesRep_Denies_Other_SalesRep()
    {
        var user = new Mock<ICurrentUser>();
        user.SetupGet(x => x.Role).Returns(EmployeeRole.SalesRep);
        user.SetupGet(x => x.EmployeeId).Returns(42);

        Assert.Throws<ForbiddenException>(() =>
            LeadGuards.EnsureCanViewBySalesRep(user.Object, 99)
        );
    }

    [Test]
    public void EnsureCanDelete_Allows_Admin()
    {
        var user = new Mock<ICurrentUser>();
        user.SetupGet(x => x.Role).Returns(EmployeeRole.Admin);

        Assert.DoesNotThrow(() => LeadGuards.EnsureCanDelete(user.Object));
    }

    [Test]
    public void EnsureCanDelete_Denies_Manager()
    {
        var user = new Mock<ICurrentUser>();
        user.SetupGet(x => x.Role).Returns(EmployeeRole.SalesManager);

        Assert.Throws<ForbiddenException>(() => LeadGuards.EnsureCanDelete(user.Object));
    }

    [Test]
    public void EnsureCanDelete_Denies_SalesRep()
    {
        var user = new Mock<ICurrentUser>();
        user.SetupGet(x => x.Role).Returns(EmployeeRole.SalesRep);

        Assert.Throws<ForbiddenException>(() => LeadGuards.EnsureCanDelete(user.Object));
    }
}
