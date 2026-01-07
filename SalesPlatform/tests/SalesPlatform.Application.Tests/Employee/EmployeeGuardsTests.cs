using Moq;
using SalesPlatform.Domain.Enums;
using SalesPlatform.Application.Employee;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Authorization;
using Entities = SalesPlatform.Domain.Entities;

namespace SalesPlatform.Application.Tests.Employee
{
    [TestFixture]
    public class EmployeeGuardsTests
    {
        private Mock<ICurrentUser> _user = null!;
        private Entities.Employee _employee = null!;

        [SetUp]
        public void SetUp()
        {
            _user = new Mock<ICurrentUser>();

            _employee = new Entities.Employee
            {
                Id = 10,
                ManagerId = 5
            };
        }

        [Test]
        public void EnsureCanCreate_Admin_IsAllowed()
        {
            _user.SetupGet(x => x.Role).Returns(EmployeeRole.Admin);

            Assert.DoesNotThrow(() =>
                EmployeeGuards.EnsureCanCreate(_user.Object));
        }

        [Test]
        public void EnsureCanCreate_NonAdmin_IsForbidden()
        {
            var roles = new[]
            {
                EmployeeRole.SalesRep,
                EmployeeRole.SalesManager
            };

            foreach (var role in roles)
            {
                _user.SetupGet(x => x.Role).Returns(role);

                Assert.Throws<ForbiddenException>(() =>
                    EmployeeGuards.EnsureCanCreate(_user.Object));
            }
        }

        [Test]
        public void EnsureCanRead_Admin_CanReadAnyone()
        {
            _user.SetupGet(x => x.Role).Returns(EmployeeRole.Admin);

            Assert.DoesNotThrow(() =>
                EmployeeGuards.EnsureCanRead(_user.Object, _employee));
        }

        [Test]
        public void EnsureCanRead_Manager_CanReadManagedEmployee()
        {
            _user.SetupGet(x => x.Role).Returns(EmployeeRole.SalesManager);
            _user.SetupGet(x => x.EmployeeId).Returns(5);

            Assert.DoesNotThrow(() =>
                EmployeeGuards.EnsureCanRead(_user.Object, _employee));
        }

        [Test]
        public void EnsureCanRead_Manager_CannotReadUnmanagedEmployee()
        {
            _user.SetupGet(x => x.Role).Returns(EmployeeRole.SalesManager);
            _user.SetupGet(x => x.EmployeeId).Returns(99);

            Assert.Throws<ForbiddenException>(() =>
                EmployeeGuards.EnsureCanRead(_user.Object, _employee));
        }

        [Test]
        public void EnsureCanRead_SalesRep_IsForbidden()
        {
            _user.SetupGet(x => x.Role).Returns(EmployeeRole.SalesRep);

            Assert.Throws<ForbiddenException>(() =>
                EmployeeGuards.EnsureCanRead(_user.Object, _employee));
        }

        [Test]
        public void EnsureCanUpdate_Admin_IsAllowed()
        {
            _user.SetupGet(x => x.Role).Returns(EmployeeRole.Admin);

            Assert.DoesNotThrow(() =>
                EmployeeGuards.EnsureCanUpdate(_user.Object));
        }

        [Test]
        public void EnsureCanUpdate_NonAdmin_IsForbidden()
        {
            var roles = new[]
            {
                EmployeeRole.SalesRep,
                EmployeeRole.SalesManager
            };

            foreach (var role in roles)
            {
                _user.SetupGet(x => x.Role).Returns(role);

                Assert.Throws<ForbiddenException>(() =>
                    EmployeeGuards.EnsureCanUpdate(_user.Object));
            }
        }

        [Test]
        public void EnsureCanDelete_Admin_IsAllowed()
        {
            _user.SetupGet(x => x.Role).Returns(EmployeeRole.Admin);

            Assert.DoesNotThrow(() =>
                EmployeeGuards.EnsureCanDelete(_user.Object));
        }

        [Test]
        public void EnsureCanDelete_NonAdmin_IsForbidden()
        {
            var roles = new[]
            {
                EmployeeRole.SalesRep,
                EmployeeRole.SalesManager
            };

            foreach (var role in roles)
            {
                _user.SetupGet(x => x.Role).Returns(role);

                Assert.Throws<ForbiddenException>(() =>
                    EmployeeGuards.EnsureCanDelete(_user.Object));
            }
        }

        [Test]
        public void EnsureCanAccessList_Admin_IsAllowed()
        {
            _user.SetupGet(x => x.Role).Returns(EmployeeRole.Admin);

            Assert.DoesNotThrow(() =>
                EmployeeGuards.EnsureCanAccessList(_user.Object));
        }

        [Test]
        public void EnsureCanAccessList_Manager_IsAllowed()
        {
            _user.SetupGet(x => x.Role).Returns(EmployeeRole.SalesManager);

            Assert.DoesNotThrow(() =>
                EmployeeGuards.EnsureCanAccessList(_user.Object));
        }

        [Test]
        public void EnsureCanAccessList_SalesRep_IsForbidden()
        {
            _user.SetupGet(x => x.Role).Returns(EmployeeRole.SalesRep);

            Assert.Throws<ForbiddenException>(() =>
                EmployeeGuards.EnsureCanAccessList(_user.Object));
        }
    }
}