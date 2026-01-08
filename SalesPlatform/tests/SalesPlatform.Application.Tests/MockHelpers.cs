using Moq;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Domain.Enums;

namespace SalesPlatform.Application.Tests
{
    public static class MockHelpers
    {
        public static ICurrentUser MockUser(EmployeeRole role, long employeeId = 1)
        {
            var mock = new Mock<ICurrentUser>();
            mock.SetupGet(x => x.Role).Returns(role);
            mock.SetupGet(x => x.EmployeeId).Returns(employeeId);
            return mock.Object;
        }
    }
}
