using Microsoft.Extensions.Logging;
using Moq;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Contact.Commands;
using SalesPlatform.Application.Contact.Handlers;
using SalesPlatform.Application.Contact.Queries;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Domain.Enums;
using SalesPlatform.Domain.Repositories;
using EmployeeRole = SalesPlatform.Domain.Enums.EmployeeRole;
using Entities = SalesPlatform.Domain.Entities;

namespace SalesPlatform.Application.Tests.Contact
{
    [TestFixture]
    public class ContactHandlersTests
    {
        private Mock<ICurrentUser> _currentUser = null!;
        private Mock<IContactRepository> _contactRepo = null!;
        private Mock<ICompanyRepository> _companyRepo = null!;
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

            _contactRepo = new Mock<IContactRepository>();
            _companyRepo = new Mock<ICompanyRepository>();
            _createHandler = new CreateContactHandler(
                new Mock<ILogger<CreateContactHandler>>().Object,
                _currentUser.Object,
                _contactRepo.Object,
                _companyRepo.Object
            );
            _updateHandler = new UpdateContactHandler(
                new Mock<ILogger<UpdateContactHandler>>().Object,
                _currentUser.Object,
                _contactRepo.Object
            );
            _deleteHandler = new DeleteContactHandler(
                new Mock<ILogger<DeleteContactHandler>>().Object,
                _currentUser.Object,
                _contactRepo.Object
            );
            _getByIdHandler = new GetContactByIdHandler(
                new Mock<ILogger<GetContactByIdHandler>>().Object,
                _currentUser.Object,
                _contactRepo.Object
            );
            _getByCompanyIdHandler = new GetContactsByCompanyIdHandler(
                new Mock<ILogger<GetContactsByCompanyIdHandler>>().Object,
                _currentUser.Object,
                _contactRepo.Object,
                _companyRepo.Object
            );
        }

        [Test]
        public async Task CreateContact_ReturnsId()
        {
            var command = new CreateContactCommand(
                "ACME",
                CompanyIndustry.Tech,
                "Alice",
                "alice@test.com",
                "123"
            );

            _contactRepo.Setup(x => x.Create(It.IsAny<Entities.Contact>())).ReturnsAsync(42L);

            var result = await _createHandler.Handle(command);

            _contactRepo.Verify(
                x =>
                    x.Create(
                        It.Is<Entities.Contact>(c =>
                            c.Name == "Alice" && c.Email == "alice@test.com" && c.Phone == "123"
                        )
                    ),
                Times.Once
            );

            Assert.That(result, Is.EqualTo(42L));
        }

        [Test]
        public async Task GetContactById_ReturnsContact()
        {
            _contactRepo
                .Setup(x => x.GetById(1))
                .ReturnsAsync(
                    new Entities.Contact
                    {
                        Id = 1,
                        Name = "Alice",
                        CompanyId = 1,
                    }
                );

            var result = await _getByIdHandler.Handle(new GetContactByIdQuery(1));

            Assert.Multiple(() =>
            {
                Assert.That(result, Is.Not.Null);
                Assert.That(result.Name, Is.EqualTo("Alice"));
            });
        }

        [Test]
        public async Task GetContactsByCompanyId_ReturnsList()
        {
            var list = new List<Entities.Contact>
            {
                new()
                {
                    Id = 1,
                    CompanyId = 1,
                    Name = "A",
                },
                new()
                {
                    Id = 2,
                    CompanyId = 1,
                    Name = "B",
                },
            };
            _contactRepo.Setup(x => x.GetByCompanyId(1)).ReturnsAsync(list);
            _companyRepo.Setup(x => x.GetById(1)).ReturnsAsync(new Entities.Company { Id = 1 });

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
            _contactRepo.Setup(x => x.GetById(1)).ReturnsAsync((Entities.Contact?)null);

            var command = new UpdateContactCommand(1, "NewName", "email@test.com", "223305", null);

            Assert.ThrowsAsync<NotFoundException>(() => _updateHandler.Handle(command));
        }

        [Test]
        public void DeleteContact_ThrowsIfNotFound()
        {
            _contactRepo.Setup(x => x.GetById(1)).ReturnsAsync((Entities.Contact?)null);

            var command = new DeleteContactCommand(1);

            Assert.ThrowsAsync<NotFoundException>(() => _deleteHandler.Handle(command));
        }
    }
}
