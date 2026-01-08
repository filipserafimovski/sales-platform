using Moq;
using SalesPlatform.Domain.Enums;
using SalesPlatform.Application.Contact;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Authorization;

namespace SalesPlatform.Application.Tests.Contact
{
    [TestFixture]
    public class ContactGuardsTests
    {
        private Mock<ICurrentUser> _user = null!;

        [SetUp]
        public void SetUp()
        {
            _user = new Mock<ICurrentUser>();
        }

        [Test]
        public void EnsureCanReadDirectly_Admin_IsAllowed()
        {
            _user.SetupGet(x => x.Role).Returns(EmployeeRole.Admin);

            Assert.DoesNotThrow(() =>
                ContactGuards.EnsureCanReadDirectly(_user.Object));
        }

        [Test]
        public void EnsureCanReadDirectly_Manager_IsAllowed()
        {
            _user.SetupGet(x => x.Role).Returns(EmployeeRole.SalesManager);

            Assert.DoesNotThrow(() =>
                ContactGuards.EnsureCanReadDirectly(_user.Object));
        }

        [Test]
        public void EnsureCanReadDirectly_SalesRep_IsForbidden()
        {
            _user.SetupGet(x => x.Role).Returns(EmployeeRole.SalesRep);

            Assert.Throws<ForbiddenException>(() =>
                ContactGuards.EnsureCanReadDirectly(_user.Object));
        }

        [Test]
        public void EnsureCanUpdate_Admin_IsAllowed()
        {
            _user.SetupGet(x => x.Role).Returns(EmployeeRole.Admin);

            Assert.DoesNotThrow(() =>
                ContactGuards.EnsureCanUpdate(_user.Object));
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
                    ContactGuards.EnsureCanUpdate(_user.Object));
            }
        }

        [Test]
        public void EnsureCanDelete_Admin_IsAllowed()
        {
            _user.SetupGet(x => x.Role).Returns(EmployeeRole.Admin);

            Assert.DoesNotThrow(() =>
                ContactGuards.EnsureCanDelete(_user.Object));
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
                    ContactGuards.EnsureCanDelete(_user.Object));
            }
        }
    }
}