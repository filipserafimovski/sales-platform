using Moq;
using SalesPlatform.Application.Abstractions.Auth;
using SalesPlatform.Application.Companies;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Domain.Enums;

namespace SalesPlatform.Application.Tests.Companies;

[TestFixture]
public class CompanyGuardsTests
{
    private Mock<ICurrentUser> _user = null!;

    [SetUp]
    public void SetUp()
    {
        _user = new Mock<ICurrentUser>();
    }

    [Test]
    public void EnsureCanUpdate_Admin_Allows()
    {
        _user.SetupGet(x => x.Role).Returns(EmployeeRole.Admin);

        Assert.DoesNotThrow(() => CompanyGuards.EnsureCanUpdate(_user.Object));
    }

    [Test]
    public void EnsureCanUpdate_NonAdmin_Throws()
    {
        _user.SetupGet(x => x.Role).Returns(EmployeeRole.SalesRep);

        Assert.Throws<ForbiddenException>(() => CompanyGuards.EnsureCanUpdate(_user.Object));
    }

    [Test]
    public void EnsureCanDelete_Admin_Allows()
    {
        _user.SetupGet(x => x.Role).Returns(EmployeeRole.Admin);

        Assert.DoesNotThrow(() => CompanyGuards.EnsureCanDelete(_user.Object));
    }

    [Test]
    public void EnsureCanDelete_NonAdmin_Throws()
    {
        _user.SetupGet(x => x.Role).Returns(EmployeeRole.SalesManager);

        Assert.Throws<ForbiddenException>(() => CompanyGuards.EnsureCanDelete(_user.Object));
    }
}
