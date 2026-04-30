using Moq;
using SalesPlatform.Application.Abstractions.Auth;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Application.Orders;
using SalesPlatform.Domain.Entities;
using SalesPlatform.Domain.Enums;

namespace SalesPlatform.Application.Tests.Orders
{
    [TestFixture]
    public class OrderGuardsTests
    {
        private static Order Order(long salesRepId) => new() { SalesRepId = salesRepId };

        private static ICurrentUser User(EmployeeRole role, long id = 1)
        {
            var mock = new Mock<ICurrentUser>();
            mock.SetupGet(x => x.Role).Returns(role);
            mock.SetupGet(x => x.EmployeeId).Returns(id);
            return mock.Object;
        }

        [Test]
        public void Create_Allows_SalesRep() =>
            Assert.DoesNotThrow(() => OrderGuards.EnsureCanCreate(User(EmployeeRole.SalesRep), 1));

        [Test]
        public void Create_Allows_Admin() =>
            Assert.DoesNotThrow(() => OrderGuards.EnsureCanCreate(User(EmployeeRole.Admin), 1));

        [Test]
        public void Create_Denies_Manager() =>
            Assert.Throws<ForbiddenException>(() =>
                OrderGuards.EnsureCanCreate(User(EmployeeRole.SalesManager), 1)
            );

        [Test]
        public void Create_Denies_OtherSalesRep() =>
            Assert.Throws<ForbiddenException>(() =>
                OrderGuards.EnsureCanCreate(User(EmployeeRole.SalesManager), 2)
            );

        [Test]
        public void Delete_Allows_Admin() =>
            Assert.DoesNotThrow(() => OrderGuards.EnsureCanDelete(User(EmployeeRole.Admin)));

        [Test]
        public void Delete_Denies_NonAdmin() =>
            Assert.Throws<ForbiddenException>(() =>
                OrderGuards.EnsureCanDelete(User(EmployeeRole.SalesRep))
            );

        [Test]
        public void ToggleLock_Allows_Admin() =>
            Assert.DoesNotThrow(() =>
                OrderGuards.EnsureCanToggleLock(User(EmployeeRole.Admin), Order(99))
            );

        [Test]
        public void ToggleLock_Allows_Owner() =>
            Assert.DoesNotThrow(() =>
                OrderGuards.EnsureCanToggleLock(User(EmployeeRole.SalesRep, 5), Order(5))
            );

        [Test]
        public void ToggleLock_Denies_Manager() =>
            Assert.Throws<ForbiddenException>(() =>
                OrderGuards.EnsureCanToggleLock(User(EmployeeRole.SalesManager, 10), Order(5))
            );

        [Test]
        public void ToggleLock_Denies_NonOwnerSalesRep() =>
            Assert.Throws<ForbiddenException>(() =>
                OrderGuards.EnsureCanToggleLock(User(EmployeeRole.SalesRep, 10), Order(5))
            );

        [Test]
        public void MutateOrderItems_Allows_Admin() =>
            Assert.DoesNotThrow(() =>
                OrderGuards.EnsureCanMutateOrderItems(User(EmployeeRole.Admin), Order(99))
            );

        [Test]
        public void MutateOrderItems_Allows_Owner() =>
            Assert.DoesNotThrow(() =>
                OrderGuards.EnsureCanMutateOrderItems(User(EmployeeRole.SalesRep, 5), Order(5))
            );

        [Test]
        public void MutateOrderItems_Denies_Manager() =>
            Assert.Throws<ForbiddenException>(() =>
                OrderGuards.EnsureCanMutateOrderItems(User(EmployeeRole.SalesManager, 10), Order(5))
            );

        [Test]
        public void MutateOrderItems_Denies_NonOwnerSalesRep() =>
            Assert.Throws<ForbiddenException>(() =>
                OrderGuards.EnsureCanMutateOrderItems(User(EmployeeRole.SalesRep, 10), Order(5))
            );

        [Test]
        public void View_Allows_Admin() =>
            Assert.DoesNotThrowAsync(async () =>
                await OrderGuards.EnsureCanView(User(EmployeeRole.Admin), Order(99))
            );

        [Test]
        public void View_Allows_Owning_SalesRep() =>
            Assert.DoesNotThrowAsync(async () =>
                await OrderGuards.EnsureCanView(User(EmployeeRole.SalesRep, 5), Order(5))
            );

        [Test]
        public void View_Denies_NonOwning_SalesRep() =>
            Assert.ThrowsAsync<ForbiddenException>(async () =>
                await OrderGuards.EnsureCanView(User(EmployeeRole.SalesRep, 5), Order(6))
            );

        [Test]
        public void View_Allows_Manager_When_Managed() =>
            Assert.DoesNotThrowAsync(async () =>
                await OrderGuards.EnsureCanView(
                    User(EmployeeRole.SalesManager, 10),
                    Order(20),
                    (_, _, _) => Task.FromResult(true)
                )
            );

        [Test]
        public void View_Denies_Manager_When_NotManaged() =>
            Assert.ThrowsAsync<ForbiddenException>(async () =>
                await OrderGuards.EnsureCanView(
                    User(EmployeeRole.SalesManager, 10),
                    Order(20),
                    (_, _, _) => Task.FromResult(false)
                )
            );

        [Test]
        public void View_Manager_Throws_When_Delegate_Missing() =>
            Assert.ThrowsAsync<InvalidOperationException>(async () =>
                await OrderGuards.EnsureCanView(User(EmployeeRole.SalesManager), Order(5))
            );

        [Test]
        public void ViewByCompany_Allows_Admin()
        {
            var user = MockHelpers.MockUser(EmployeeRole.Admin);

            Assert.DoesNotThrow(() => OrderGuards.EnsureCanViewByCompany(user));
        }

        [Test]
        public void ViewByCompany_Denies_NonAdmin()
        {
            var salesRep = MockHelpers.MockUser(EmployeeRole.SalesRep);
            var manager = MockHelpers.MockUser(EmployeeRole.SalesManager);

            Assert.Throws<ForbiddenException>(() => OrderGuards.EnsureCanViewByCompany(salesRep));

            Assert.Throws<ForbiddenException>(() => OrderGuards.EnsureCanViewByCompany(manager));
        }

        [Test]
        public void ViewSalesRepScope_Allows_Manager_When_Managed() =>
            Assert.DoesNotThrowAsync(async () =>
                await OrderGuards.EnsureCanViewSalesRepScope(
                    User(EmployeeRole.SalesManager, 10),
                    20,
                    (_, _, _) => Task.FromResult(true),
                    CancellationToken.None,
                    "Denied."
                )
            );

        [Test]
        public void ViewSalesRepScope_Denies_Manager_When_NotManaged() =>
            Assert.ThrowsAsync<ForbiddenException>(async () =>
                await OrderGuards.EnsureCanViewSalesRepScope(
                    User(EmployeeRole.SalesManager, 10),
                    20,
                    (_, _, _) => Task.FromResult(false),
                    CancellationToken.None,
                    "Denied."
                )
            );

        [Test]
        public void ViewManagerScope_Allows_Manager_Self()
        {
            Assert.DoesNotThrow(() =>
                OrderGuards.EnsureCanViewManagerScope(
                    User(EmployeeRole.SalesManager, 10),
                    10,
                    "Denied."
                )
            );
        }

        [Test]
        public void ViewManagerScope_Denies_Other_Manager()
        {
            Assert.Throws<ForbiddenException>(() =>
                OrderGuards.EnsureCanViewManagerScope(
                    User(EmployeeRole.SalesManager, 10),
                    20,
                    "Denied."
                )
            );
        }
    }
}
