using Microsoft.Extensions.Logging;
using Moq;
using SalesPlatform.Application.Abstractions.Auth;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.Common.Pagination;
using SalesPlatform.Application.Contacts.Commands;
using SalesPlatform.Application.Contacts.DTOs;
using SalesPlatform.Application.Contacts.Handlers;
using SalesPlatform.Application.Contacts.Queries;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Domain.Entities;
using SalesPlatform.Domain.Enums;

namespace SalesPlatform.Application.Tests.Contacts
{
    [TestFixture]
    public class ContactHandlersTests
    {
        private Mock<ICurrentUser> _currentUser = null!;

        private Mock<IRepository> _repo = null!;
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

            _repo = new Mock<IRepository>();
            _contactRepo = new Mock<IContactRepository>();
            _companyRepo = new Mock<ICompanyRepository>();

            _repo.SetupGet(x => x.Contacts).Returns(_contactRepo.Object);
            _repo.SetupGet(x => x.Companies).Returns(_companyRepo.Object);

            _createHandler = new CreateContactHandler(
                new Mock<ILogger<CreateContactHandler>>().Object,
                _currentUser.Object,
                _repo.Object
            );
            _updateHandler = new UpdateContactHandler(
                new Mock<ILogger<UpdateContactHandler>>().Object,
                _currentUser.Object,
                _repo.Object
            );
            _deleteHandler = new DeleteContactHandler(
                new Mock<ILogger<DeleteContactHandler>>().Object,
                _currentUser.Object,
                _repo.Object
            );
            _getByIdHandler = new GetContactByIdHandler(
                new Mock<ILogger<GetContactByIdHandler>>().Object,
                _currentUser.Object,
                _repo.Object
            );
            _getByCompanyIdHandler = new GetContactsByCompanyIdHandler(
                new Mock<ILogger<GetContactsByCompanyIdHandler>>().Object,
                _currentUser.Object,
                _repo.Object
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

            _contactRepo
                .Setup(x => x.Create(It.IsAny<Contact>(), CancellationToken.None))
                .ReturnsAsync(42L);

            var result = await _createHandler.Handle(command, CancellationToken.None);

            _contactRepo.Verify(
                x =>
                    x.Create(
                        It.Is<Contact>(c =>
                            c.Name == "Alice" && c.Email == "alice@test.com" && c.Phone == "123"
                        ),
                        CancellationToken.None
                    ),
                Times.Once
            );

            Assert.That(result, Is.EqualTo(42L));
        }

        [Test]
        public async Task CreateContact_WithOtherIndustry_CreatesCompanyWithCustomIndustry()
        {
            var command = new CreateContactCommand(
                "ACME",
                CompanyIndustry.Other,
                "Alice",
                "alice-other@test.com",
                "123",
                "  Biotechnology  "
            );

            _companyRepo
                .Setup(x => x.Create(It.IsAny<Company>(), CancellationToken.None))
                .Callback<Company, CancellationToken>((company, _) => company.Id = 88)
                .ReturnsAsync(88L);
            _contactRepo
                .Setup(x => x.Create(It.IsAny<Contact>(), CancellationToken.None))
                .ReturnsAsync(42L);

            await _createHandler.Handle(command, CancellationToken.None);

            _companyRepo.Verify(
                x =>
                    x.GetByNameAndIndustry(
                        "ACME",
                        CompanyIndustry.Other,
                        "Biotechnology",
                        CancellationToken.None
                    ),
                Times.Once
            );
            _companyRepo.Verify(
                x =>
                    x.Create(
                        It.Is<Company>(company =>
                            company.Name == "ACME"
                            && company.Industry == CompanyIndustry.Other
                            && company.CustomIndustryName == "Biotechnology"
                        ),
                        CancellationToken.None
                    ),
                Times.Once
            );
        }

        [Test]
        public async Task GetContactById_ReturnsContact()
        {
            _contactRepo
                .Setup(x => x.GetById(1, CancellationToken.None))
                .ReturnsAsync(new Contact() { Id = 1 });

            _contactRepo
                .Setup(x => x.GetDtoById(1, CancellationToken.None))
                .ReturnsAsync(new ContactDto(1, "Alice", "", null, "Co1", DateTime.UtcNow));

            var result = await _getByIdHandler.Handle(
                new GetContactByIdQuery(1),
                CancellationToken.None
            );

            Assert.Multiple(() =>
            {
                Assert.That(result, Is.Not.Null);
                Assert.That(result.Name, Is.EqualTo("Alice"));
            });
        }

        [Test]
        public async Task GetContactsByCompanyId_ReturnsList()
        {
            var list = new List<ContactDto>
            {
                new(1, "A", "", null, "", null),
                new(2, "B", "", null, "", null),
            };
            _contactRepo
                .Setup(x => x.GetByCompanyId(1, 1, 50, null, CancellationToken.None))
                .ReturnsAsync(new PagedResult<ContactDto>(list, 1, 50, list.Count));
            _companyRepo
                .Setup(x => x.GetById(1, CancellationToken.None))
                .ReturnsAsync(
                    new Company()
                    {
                        Id = 1,
                        Name = "Co1",
                        Industry = CompanyIndustry.Tech,
                        CreatedAt = DateTime.Now,
                    }
                );

            var result = await _getByCompanyIdHandler.Handle(
                new GetContactsByCompanyIdQuery(1, 1, 50),
                CancellationToken.None
            );

            Assert.Multiple(() =>
            {
                Assert.That(result.Items, Has.Count.EqualTo(2));
                Assert.That(result.TotalCount, Is.EqualTo(2));
                Assert.That(result.Items.Any(c => c.Name == "A"));
            });
        }

        [Test]
        public void UpdateContact_ThrowsIfNotFound()
        {
            _contactRepo
                .Setup(x => x.GetById(1, CancellationToken.None))
                .ReturnsAsync((Contact?)null);

            var command = new UpdateContactCommand(1, "NewName", "email@test.com", "223305", null);

            Assert.ThrowsAsync<NotFoundException>(() =>
                _updateHandler.Handle(command, CancellationToken.None)
            );
        }

        [Test]
        public void DeleteContact_ThrowsIfNotFound()
        {
            _contactRepo
                .Setup(x => x.GetById(1, CancellationToken.None))
                .ReturnsAsync((Contact?)null);

            var command = new DeleteContactCommand(1);

            Assert.ThrowsAsync<NotFoundException>(() =>
                _deleteHandler.Handle(command, CancellationToken.None)
            );
        }
    }
}
