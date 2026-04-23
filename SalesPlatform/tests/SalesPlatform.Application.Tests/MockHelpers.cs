using System.Data.Common;
using Moq;
using SalesPlatform.Application.Abstractions.Auth;
using SalesPlatform.Application.Abstractions.Repositories;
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

        public static IUnitOfWork MockUnitOfWork()
        {
            var uowMock = new Mock<IUnitOfWork>();
            var fakeConnection = new Mock<DbConnection>();
            var fakeTransaction = new Mock<DbTransaction>();

            uowMock.SetupGet(u => u.Connection).Returns(fakeConnection.Object);
            uowMock.SetupGet(u => u.Transaction).Returns(fakeTransaction.Object);
            uowMock
                .Setup(u => u.GetOpenConnectionAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(fakeConnection.Object);
            uowMock
                .Setup(u => u.BeginTransactionAsync(CancellationToken.None))
                .Returns(Task.CompletedTask);
            uowMock.Setup(u => u.CommitAsync(CancellationToken.None)).Returns(Task.CompletedTask);
            uowMock.Setup(u => u.RollbackAsync()).Returns(Task.CompletedTask);

            return uowMock.Object;
        }
    }
}
