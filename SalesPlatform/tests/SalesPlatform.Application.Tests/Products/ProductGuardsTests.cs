using SalesPlatform.Application.Exceptions;
using SalesPlatform.Application.Products;
using SalesPlatform.Domain.Enums;

namespace SalesPlatform.Application.Tests.Products;

[TestFixture]
public class ProductGuardsTests
{
    [Test]
    public void EnsureCanCreate_Allows_Admin()
    {
        Assert.DoesNotThrow(() =>
            ProductGuards.EnsureCanCreate(MockHelpers.MockUser(EmployeeRole.Admin))
        );
    }

    [TestCase(EmployeeRole.SalesRep)]
    [TestCase(EmployeeRole.SalesManager)]
    public void EnsureCanCreate_Denies_NonAdmin(EmployeeRole role)
    {
        Assert.Throws<ForbiddenException>(() =>
            ProductGuards.EnsureCanCreate(MockHelpers.MockUser(role))
        );
    }

    [Test]
    public void EnsureCanUpdate_Allows_Admin()
    {
        Assert.DoesNotThrow(() =>
            ProductGuards.EnsureCanUpdate(MockHelpers.MockUser(EmployeeRole.Admin))
        );
    }

    [TestCase(EmployeeRole.SalesRep)]
    [TestCase(EmployeeRole.SalesManager)]
    public void EnsureCanUpdate_Denies_NonAdmin(EmployeeRole role)
    {
        Assert.Throws<ForbiddenException>(() =>
            ProductGuards.EnsureCanUpdate(MockHelpers.MockUser(role))
        );
    }

    [Test]
    public void EnsureCanDelete_Allows_Admin()
    {
        Assert.DoesNotThrow(() =>
            ProductGuards.EnsureCanDelete(MockHelpers.MockUser(EmployeeRole.Admin))
        );
    }

    [TestCase(EmployeeRole.SalesRep)]
    [TestCase(EmployeeRole.SalesManager)]
    public void EnsureCanDelete_Denies_NonAdmin(EmployeeRole role)
    {
        Assert.Throws<ForbiddenException>(() =>
            ProductGuards.EnsureCanDelete(MockHelpers.MockUser(role))
        );
    }
}
