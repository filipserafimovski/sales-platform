using Moq;
using SalesPlatform.Domain.Enums;
using SalesPlatform.Application.Order;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Authorization;
using Entities = SalesPlatform.Domain.Entities;

namespace SalesPlatform.Application.Tests.Order
{
    [TestFixture]
    public class OrderGuardsTests
    {
        private static Entities.Order Order(long salesRepId) =>
            new() { SalesRepId = salesRepId };

        private static ICurrentUser User(EmployeeRole role, long id = 1)
        {
            var mock = new Mock<ICurrentUser>();
            mock.SetupGet(x => x.Role).Returns(role);
            mock.SetupGet(x => x.EmployeeId).Returns(id);
            return mock.Object;
        }

        [Test]
        public void Create_Allows_SalesRep()
            => Assert.DoesNotThrow(() =>
                OrderGuards.EnsureCanCreate(User(EmployeeRole.SalesRep)));

        [Test]
        public void Create_Allows_Admin()
            => Assert.DoesNotThrow(() =>
                OrderGuards.EnsureCanCreate(User(EmployeeRole.Admin)));

        [Test]
        public void Create_Denies_Manager()
            => Assert.Throws<ForbiddenException>(() =>
                OrderGuards.EnsureCanCreate(User(EmployeeRole.SalesManager)));

        [Test]
        public void Delete_Allows_Admin()
            => Assert.DoesNotThrow(() =>
                OrderGuards.EnsureCanDelete(User(EmployeeRole.Admin)));

        [Test]
        public void Delete_Denies_NonAdmin()
            => Assert.Throws<ForbiddenException>(() =>
                OrderGuards.EnsureCanDelete(User(EmployeeRole.SalesRep)));

        [Test]
        public async Task View_Allows_Admin()
            => Assert.DoesNotThrowAsync(async() =>
                await OrderGuards.EnsureCanView(
                    User(EmployeeRole.Admin),
                    Order(99)));

        [Test]
        public async Task View_Allows_Owning_SalesRep()
            => Assert.DoesNotThrowAsync(async() =>
                await OrderGuards.EnsureCanView(
                    User(EmployeeRole.SalesRep, 5),
                    Order(5)));

        [Test]
        public async Task View_Denies_NonOwning_SalesRep()
            => Assert.ThrowsAsync<ForbiddenException>(async() =>
                await OrderGuards.EnsureCanView(
                    User(EmployeeRole.SalesRep, 5),
                    Order(6)));

        [Test]
        public async Task View_Allows_Manager_When_Managed()
            => Assert.DoesNotThrowAsync(async() =>
                await OrderGuards.EnsureCanView(
                    User(EmployeeRole.SalesManager, 10),
                    Order(20),
                    (managerId, salesRepId) => Task.FromResult(true)));

        [Test]
        public async Task View_Denies_Manager_When_NotManaged()
            => Assert.ThrowsAsync<ForbiddenException>(async() =>
                await OrderGuards.EnsureCanView(
                    User(EmployeeRole.SalesManager, 10),
                    Order(20),
                    (managerId, salesRepId) => Task.FromResult(false)));

        [Test]
        public async Task View_Manager_Throws_When_Delegate_Missing()
            => Assert.ThrowsAsync<InvalidOperationException>(async() =>
                await OrderGuards.EnsureCanView(
                    User(EmployeeRole.SalesManager),
                    Order(5)));

        [Test]
        public void ViewByCompany_Allows_Admin()
        {
            var user = MockHelpers.MockUser(EmployeeRole.Admin);

            Assert.DoesNotThrow(() =>
                OrderGuards.EnsureCanViewByCompany(user));
        }

        [Test]
        public void ViewByCompany_Denies_NonAdmin()
        {
            var salesRep = MockHelpers.MockUser(EmployeeRole.SalesRep);
            var manager = MockHelpers.MockUser(EmployeeRole.SalesManager);

            Assert.Throws<ForbiddenException>(() =>
                OrderGuards.EnsureCanViewByCompany(salesRep));

            Assert.Throws<ForbiddenException>(() =>
                OrderGuards.EnsureCanViewByCompany(manager));
        }
    }
}
