using Moq;
using SalesPlatform.Domain.Repositories;
using SalesPlatform.Application.Abstractions;
using Entities = SalesPlatform.Domain.Entities;
using SalesPlatform.Application.Contact.Queries;
using SalesPlatform.Application.Contact.Commands;
using SalesPlatform.Application.Contact.Handlers;
using EmployeeRole = SalesPlatform.Domain.Enums.EmployeeRole;

namespace SalesPlatform.Application.Tests.Contact
{
    [TestFixture]
    public class ContactHandlersTests
    {
        private Mock<ICurrentUser> _currentUser = null!;
        private Mock<IContactRepository> _repo = null!;
        private CreateContactHandler _createHandler = null!;
        private UpdateContactHandler _updateHandler = null!;
        private DeleteContactHandler _deleteHandler = null!;
        private GetContactByIdHandler _getByIdHandler = null!;
        private GetContactsByCompanyIdHandler _getByCompanyIdHandler = null!;

        [SetUp]
        public void SetUp()
        {
            _currentUser = new Mock<ICurrentUser>();
            _currentUser.Setup(x => x.Role).Returns(EmployeeRole.Admin);

            _repo = new Mock<IContactRepository>();
            _createHandler = new CreateContactHandler(_repo.Object);
            _updateHandler = new UpdateContactHandler(_currentUser.Object, _repo.Object);
            _deleteHandler = new DeleteContactHandler(_currentUser.Object, _repo.Object);
            _getByIdHandler = new GetContactByIdHandler(_currentUser.Object, _repo.Object);
            _getByCompanyIdHandler = new GetContactsByCompanyIdHandler(_currentUser.Object, _repo.Object);
        }

        [Test]
        public async Task CreateContact_ReturnsId()
        {
            _repo.Setup(x => x.Create(It.IsAny<Entities.Contact>())).ReturnsAsync(42L);

            var command = new CreateContactCommand(1, "Alice", "alice@test.com", "123456");
            var result = await _createHandler.Handle(command);

            _repo.Verify(x => x.Create(It.Is<Entities.Contact>(c => c.Name == "Alice" && c.CompanyId == 1)), Times.Once);
            Assert.That(result, Is.EqualTo(42L));
        }

        [Test]
        public async Task GetContactById_ReturnsContact()
        {
            _repo.Setup(x => x.GetById(1)).ReturnsAsync(new Entities.Contact { Id = 1, Name = "Alice", CompanyId = 1 });

            var result = await _getByIdHandler.Handle(new GetContactByIdQuery(1));

            Assert.Multiple(() =>
            {
                Assert.That(result, Is.Not.Null);
                Assert.That(result!.Name, Is.EqualTo("Alice"));
            });
        }

        [Test]
        public async Task GetContactsByCompanyId_ReturnsList()
        {
            var list = new List<Entities.Contact>
            {
                new() { Id = 1, CompanyId = 1, Name = "A" },
                new() { Id = 2, CompanyId = 1, Name = "B" }
            };
            _repo.Setup(x => x.GetByCompanyId(1)).ReturnsAsync(list);

            var result = await _getByCompanyIdHandler.Handle(new GetContactsByCompanyIdQuery(1));

            Assert.Multiple(() =>
            {
                Assert.That(result, Has.Count.EqualTo(2));
                Assert.That(result.Any(c => c.Name == "A"));
            });
        }

        [Test]
        public void UpdateContact_ThrowsIfNotFound()
        {
            _repo.Setup(x => x.GetById(1)).ReturnsAsync((Entities.Contact?)null);

            var command = new UpdateContactCommand(1, 1, "NewName", "email@test.com", null);

            Assert.ThrowsAsync<InvalidOperationException>(() => _updateHandler.Handle(command));
        }

        [Test]
        public void DeleteContact_ThrowsIfNotFound()
        {
            _repo.Setup(x => x.GetById(1)).ReturnsAsync((Entities.Contact?)null);

            var command = new DeleteContactCommand(1);

            Assert.ThrowsAsync<InvalidOperationException>(() => _deleteHandler.Handle(command));
        }
    }
}