using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using SalesPlatform.Application.Abstractions.Caching;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.Employees.Commands;
using SalesPlatform.Application.Employees.Handlers;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Domain.Enums;

namespace SalesPlatform.Application.Tests.Employees;

[TestFixture]
public class ReassignEmployeesHandlerTests
{
    [Test]
    public void Handle_WhenCurrentUserIsNotAdmin_ThrowsForbiddenBeforeRepositoryAccess()
    {
        var repository = new Mock<IRepository>(MockBehavior.Strict);
        var cache = new Mock<ICache>(MockBehavior.Strict);
        var handler = new ReassignEmployeesHandler(
            NullLogger<ReassignEmployeesHandler>.Instance,
            MockHelpers.MockUser(EmployeeRole.SalesManager),
            repository.Object,
            cache.Object
        );

        Assert.ThrowsAsync<ForbiddenException>(() =>
            handler.Handle(new ReassignEmployeesCommand(1, 2), CancellationToken.None)
        );

        repository.VerifyNoOtherCalls();
        cache.VerifyNoOtherCalls();
    }
}
