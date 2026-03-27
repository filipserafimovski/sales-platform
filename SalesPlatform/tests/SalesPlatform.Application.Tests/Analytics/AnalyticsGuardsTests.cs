using Moq;
using SalesPlatform.Application.Abstractions.Auth;
using SalesPlatform.Application.Analytics;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Domain.Enums;

namespace SalesPlatform.Application.Tests.Analytics
{
    [TestFixture]
    public class AnalyticsGuardsTests
    {
        private static ICurrentUser User(EmployeeRole role, long id = 1)
        {
            var mock = new Mock<ICurrentUser>();
            mock.SetupGet(x => x.Role).Returns(role);
            mock.SetupGet(x => x.EmployeeId).Returns(id);
            return mock.Object;
        }

        [Test]
        public void GlobalAnalytics_Allows_Admin() =>
            Assert.DoesNotThrow(() =>
                AnalyticsGuards.EnsureCanAccessGlobalAnalytics(User(EmployeeRole.Admin))
            );

        [Test]
        public void GlobalAnalytics_Denies_Manager() =>
            Assert.Throws<ForbiddenException>(() =>
                AnalyticsGuards.EnsureCanAccessGlobalAnalytics(User(EmployeeRole.SalesManager))
            );

        [Test]
        public void GlobalAnalytics_Denies_SalesRep() =>
            Assert.Throws<ForbiddenException>(() =>
                AnalyticsGuards.EnsureCanAccessGlobalAnalytics(User(EmployeeRole.SalesRep))
            );

        [Test]
        public void ManagerAnalytics_Allows_Admin() =>
            Assert.DoesNotThrow(() =>
                AnalyticsGuards.EnsureCanAccessManagerAnalytics(User(EmployeeRole.Admin), 42)
            );

        [Test]
        public void ManagerAnalytics_Allows_Manager_ForSelf() =>
            Assert.DoesNotThrow(() =>
                AnalyticsGuards.EnsureCanAccessManagerAnalytics(
                    User(EmployeeRole.SalesManager, 42),
                    42
                )
            );

        [Test]
        public void ManagerAnalytics_Denies_Manager_ForOther() =>
            Assert.Throws<ForbiddenException>(() =>
                AnalyticsGuards.EnsureCanAccessManagerAnalytics(
                    User(EmployeeRole.SalesManager, 10),
                    42
                )
            );

        [Test]
        public void ManagerAnalytics_Denies_SalesRep() =>
            Assert.Throws<ForbiddenException>(() =>
                AnalyticsGuards.EnsureCanAccessManagerAnalytics(User(EmployeeRole.SalesRep), 42)
            );

        [Test]
        public void SalesRepAnalytics_Allows_Admin() =>
            Assert.DoesNotThrowAsync(async () =>
                await AnalyticsGuards.EnsureCanAccessEmployeeAnalytics(
                    User(EmployeeRole.Admin),
                    employeeId: 100,
                    isManagedByDelegate: (_, _, _) => Task.FromResult(false),
                    CancellationToken.None
                )
            );

        [Test]
        public void SalesRepAnalytics_Allows_Manager_ForManagedRep()
        {
            var manager = User(EmployeeRole.SalesManager, 42);
            Func<long, long, CancellationToken, Task<bool>> isManagedBy = (repId, managerId, _) =>
                Task.FromResult(repId == 100 && managerId == 42);

            Assert.DoesNotThrowAsync(async () =>
                await AnalyticsGuards.EnsureCanAccessEmployeeAnalytics(
                    manager,
                    100,
                    isManagedBy,
                    CancellationToken.None
                )
            );
        }

        [Test]
        public void SalesRepAnalytics_Denies_Manager_ForUnmanagedRep()
        {
            var manager = User(EmployeeRole.SalesManager, 42);
            Func<long, long, CancellationToken, Task<bool>> isManagedBy = (_, _, _) =>
                Task.FromResult(false);

            Assert.ThrowsAsync<ForbiddenException>(async () =>
                await AnalyticsGuards.EnsureCanAccessEmployeeAnalytics(
                    manager,
                    100,
                    isManagedBy,
                    CancellationToken.None
                )
            );
        }

        [Test]
        public void SalesRepAnalytics_Denies_SalesRep()
        {
            var rep = User(EmployeeRole.SalesRep, 5);
            Func<long, long, CancellationToken, Task<bool>> dummyDelegate = (_, _, _) =>
                Task.FromResult(true);

            Assert.ThrowsAsync<ForbiddenException>(async () =>
                await AnalyticsGuards.EnsureCanAccessEmployeeAnalytics(
                    rep,
                    100,
                    dummyDelegate,
                    CancellationToken.None
                )
            );
        }

        [Test]
        public void AnalyticsEntry_Allows_Admin() =>
            Assert.DoesNotThrow(() =>
                AnalyticsGuards.EnsureCanAccessAnalytics(User(EmployeeRole.Admin))
            );

        [Test]
        public void AnalyticsEntry_Allows_Manager() =>
            Assert.DoesNotThrow(() =>
                AnalyticsGuards.EnsureCanAccessAnalytics(User(EmployeeRole.SalesManager))
            );

        [Test]
        public void AnalyticsEntry_Denies_SalesRep() =>
            Assert.Throws<ForbiddenException>(() =>
                AnalyticsGuards.EnsureCanAccessAnalytics(User(EmployeeRole.SalesRep))
            );
    }
}
