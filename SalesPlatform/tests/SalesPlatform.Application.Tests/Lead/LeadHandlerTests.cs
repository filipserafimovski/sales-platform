using Microsoft.Extensions.Logging;
using Moq;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Application.Lead.Commands;
using SalesPlatform.Application.Lead.Handlers;
using SalesPlatform.Application.Lead.Queries;
using SalesPlatform.Domain.Enums;
using SalesPlatform.Domain.Repositories;
using Entities = SalesPlatform.Domain.Entities;

namespace SalesPlatform.Application.Tests.Lead
{
    [TestFixture]
    public class LeadHandlersTests
    {
        private Mock<ICurrentUser> _currentUser = null!;
        private Mock<ILeadRepository> _leadRepo = null!;
        private Mock<IContactRepository> _contactRepo = null!;
        private Mock<ICompanyRepository> _companyRepo = null!;
        private Mock<INoCallListRepository> _nclRepo = null!;
        private Mock<IEmployeeRepository> _employeeRepo = null!;
        private CreateLeadHandler _createHandler = null!;
        private UpdateLeadStatusHandler _updateHandler = null!;
        private DeleteLeadHandler _deleteHandler = null!;
        private GetLeadByIdHandler _getByIdHandler = null!;
        private GetLeadsByContactIdHandler _getByContactIdHandler = null!;
        private GetLeadsBySalesRepIdHandler _getBySalesRepIdHandler = null!;

        [SetUp]
        public void SetUp()
        {
            _currentUser = new Mock<ICurrentUser>();
            _currentUser.SetupGet(x => x.Role).Returns(EmployeeRole.Admin);

            _leadRepo = new Mock<ILeadRepository>();
            _leadRepo.Setup(x => x.Create(It.IsAny<Entities.Lead>())).ReturnsAsync(101L);

            _contactRepo = new Mock<IContactRepository>();
            _contactRepo
                .Setup(x => x.GetByEmail("a@test.com"))
                .ReturnsAsync(new Entities.Contact { Id = 5 });

            _companyRepo = new Mock<ICompanyRepository>();

            _nclRepo = new Mock<INoCallListRepository>();
            _nclRepo.Setup(x => x.IsContactBlocked(It.IsAny<long>())).ReturnsAsync(false);
            _nclRepo.Setup(x => x.IsCompanyBlocked(It.IsAny<long>())).ReturnsAsync(false);

            _employeeRepo = new Mock<IEmployeeRepository>();

            _createHandler = new CreateLeadHandler(
                new Mock<ILogger<CreateLeadHandler>>().Object,
                _currentUser.Object,
                MockHelpers.MockUnitOfWork(),
                _leadRepo.Object,
                _contactRepo.Object,
                _companyRepo.Object,
                _nclRepo.Object
            );
            _updateHandler = new UpdateLeadStatusHandler(
                new Mock<ILogger<UpdateLeadStatusHandler>>().Object,
                _currentUser.Object,
                _leadRepo.Object
            );
            _deleteHandler = new DeleteLeadHandler(
                new Mock<ILogger<DeleteLeadHandler>>().Object,
                _currentUser.Object,
                _leadRepo.Object
            );
            _getByIdHandler = new GetLeadByIdHandler(
                new Mock<ILogger<GetLeadByIdHandler>>().Object,
                _currentUser.Object,
                _leadRepo.Object
            );
            _getByContactIdHandler = new GetLeadsByContactIdHandler(
                new Mock<ILogger<GetLeadsByContactIdHandler>>().Object,
                _currentUser.Object,
                _leadRepo.Object,
                _contactRepo.Object
            );
            _getBySalesRepIdHandler = new GetLeadsBySalesRepIdHandler(
                new Mock<ILogger<GetLeadsBySalesRepIdHandler>>().Object,
                _currentUser.Object,
                _leadRepo.Object,
                _employeeRepo.Object
            );
        }

        [Test]
        public async Task CreateLead_ReturnsId()
        {
            _contactRepo
                .Setup(x => x.GetById(5))
                .ReturnsAsync(new Entities.Contact { Id = 5, CompanyId = 1 });

            _currentUser.Setup(x => x.EmployeeId).Returns(100L);

            var command = new CreateLeadCommand(
                "Alice",
                "a@test.com",
                null,
                "ACME",
                CompanyIndustry.Tech
            );

            var result = await _createHandler.Handle(command);

            _leadRepo.Verify(
                x => x.Create(It.Is<Entities.Lead>(l => l.ContactId == 5 && l.SalesRepId == 100L)),
                Times.Once
            );

            Assert.That(result, Is.EqualTo(101L));
        }

        [Test]
        public async Task UpdateLeadStatus_CallsRepo()
        {
            var lead = new Entities.Lead
            {
                Id = 1,
                ContactId = 5,
                SalesRepId = 2,
                Status = LeadStatus.Contacted,
            };
            _leadRepo.Setup(x => x.GetById(1)).ReturnsAsync(lead);

            var command = new UpdateLeadStatusCommand(1, LeadStatus.Qualified);
            await _updateHandler.Handle(command);

            _leadRepo.Verify(x => x.UpdateStatus(1, LeadStatus.Qualified), Times.Once);
        }

        [Test]
        public void DeleteLead_ThrowsIfNotFound()
        {
            _leadRepo.Setup(x => x.GetById(1)).ReturnsAsync((Entities.Lead?)null);
            var command = new DeleteLeadCommand(1);

            Assert.ThrowsAsync<NotFoundException>(() => _deleteHandler.Handle(command));
        }

        [Test]
        public async Task GetLeadById_ReturnsLead()
        {
            var lead = new Entities.Lead
            {
                Id = 1,
                ContactId = 5,
                SalesRepId = 2,
                Status = LeadStatus.Contacted,
            };
            _leadRepo.Setup(x => x.GetById(1)).ReturnsAsync(lead);

            var result = await _getByIdHandler.Handle(new GetLeadByIdQuery(1));

            Assert.That(result, Is.Not.Null);
            Assert.That(result.Id, Is.EqualTo(1));
        }

        [Test]
        public async Task GetLeadsByContactId_ReturnsList()
        {
            var list = new List<Entities.Lead>
            {
                new()
                {
                    Id = 1,
                    ContactId = 5,
                    SalesRepId = 2,
                    Status = LeadStatus.Contacted,
                },
                new()
                {
                    Id = 2,
                    ContactId = 5,
                    SalesRepId = 3,
                    Status = LeadStatus.Contacted,
                },
            };

            _leadRepo.Setup(x => x.GetByContactId(5)).ReturnsAsync(list);
            _contactRepo.Setup(x => x.GetById(5)).ReturnsAsync(new Entities.Contact() { Id = 5 });

            var result = await _getByContactIdHandler.Handle(new GetLeadsByContactIdQuery(5));

            Assert.Multiple(() =>
            {
                Assert.That(result, Has.Count.EqualTo(2));
                Assert.That(result.Any(l => l.SalesRepId == 2));
            });
        }

        [Test]
        public async Task GetLeadsBySalesRepId_ReturnsList()
        {
            var list = new List<Entities.Lead>
            {
                new()
                {
                    Id = 1,
                    ContactId = 5,
                    SalesRepId = 2,
                    Status = LeadStatus.Contacted,
                },
                new()
                {
                    Id = 2,
                    ContactId = 6,
                    SalesRepId = 2,
                    Status = LeadStatus.Contacted,
                },
            };

            _leadRepo.Setup(x => x.GetBySalesRepId(2)).ReturnsAsync(list);
            _employeeRepo.Setup(x => x.GetById(2)).ReturnsAsync(new Entities.Employee() { Id = 2 });

            var result = await _getBySalesRepIdHandler.Handle(new GetLeadsBySalesRepIdQuery(2));

            Assert.Multiple(() =>
            {
                Assert.That(result, Has.Count.EqualTo(2));
                Assert.That(result.All(l => l.SalesRepId == 2));
            });
        }

        [Test]
        public async Task CreateLead_WithExistingContact_Succeeds()
        {
            var existingContact = new Entities.Contact
            {
                Id = 5,
                CompanyId = 10,
                Name = "Alice",
                Email = "alice@test.com",
            };

            _contactRepo.Setup(x => x.GetByEmail("alice@test.com")).ReturnsAsync(existingContact);

            _contactRepo.Setup(x => x.GetById(5)).ReturnsAsync(existingContact);

            _currentUser.Setup(x => x.EmployeeId).Returns(2L);

            var command = new CreateLeadCommand(
                Name: "Alice",
                Email: "alice@test.com",
                Phone: null,
                CompanyName: "ACME",
                CompanyIndustry.Tech
            );

            var result = await _createHandler.Handle(command);

            _leadRepo.Verify(
                x => x.Create(It.Is<Entities.Lead>(l => l.ContactId == 5 && l.SalesRepId == 2)),
                Times.Once
            );

            Assert.That(result, Is.EqualTo(101L));
        }

        [Test]
        public async Task CreateLead_WithNewContactAndCompany_CreatesBoth()
        {
            _contactRepo
                .Setup(x => x.GetByEmail("new@test.com"))
                .ReturnsAsync((Entities.Contact?)null);

            _companyRepo
                .Setup(x => x.GetByNameAndIndustry("NewCo", CompanyIndustry.Finance))
                .ReturnsAsync((Entities.Company?)null);

            _companyRepo
                .Setup(x => x.Create(It.IsAny<Entities.Company>()))
                .Callback<Entities.Company>(c => c.Id = 99)
                .ReturnsAsync(99L);

            _contactRepo
                .Setup(x => x.Create(It.IsAny<Entities.Contact>()))
                .Callback<Entities.Contact>(c => c.Id = 100)
                .ReturnsAsync(100L);

            _leadRepo.Setup(x => x.Create(It.IsAny<Entities.Lead>())).ReturnsAsync(101L);

            var command = new CreateLeadCommand(
                Name: "Bob",
                Email: "new@test.com",
                Phone: "123",
                CompanyName: "NewCo",
                CompanyIndustry.Finance
            );

            var result = await _createHandler.Handle(command);

            _companyRepo.Verify(
                x => x.Create(It.Is<Entities.Company>(c => c.Name == "NewCo")),
                Times.Once
            );
            _contactRepo.Verify(
                x =>
                    x.Create(
                        It.Is<Entities.Contact>(c => c.Email == "new@test.com" && c.CompanyId == 99)
                    ),
                Times.Once
            );
            _leadRepo.Verify(x => x.Create(It.IsAny<Entities.Lead>()), Times.Once);

            Assert.That(result, Is.EqualTo(101L));
        }

        [Test]
        public void CreateLead_ThrowsIfContactOrCompanyOnNoCallList()
        {
            var command = new CreateLeadCommand(
                "Alice",
                "blocked@test.com",
                null,
                "BlockedCo",
                CompanyIndustry.Tech
            );

            _contactRepo
                .Setup(x => x.GetByEmail("blocked@test.com"))
                .ReturnsAsync((Entities.Contact?)null);

            _companyRepo
                .Setup(x => x.GetByNameAndIndustry("BlockedCo", CompanyIndustry.Tech))
                .ReturnsAsync((Entities.Company?)null);

            _companyRepo.Setup(x => x.Create(It.IsAny<Entities.Company>())).ReturnsAsync(50L);

            _contactRepo
                .Setup(x => x.Create(It.IsAny<Entities.Contact>()))
                .Callback<Entities.Contact>(c => c.Id = 101)
                .ReturnsAsync(101L);

            _contactRepo
                .Setup(x => x.GetById(101))
                .ReturnsAsync(
                    new Entities.Contact
                    {
                        Id = 101,
                        CompanyId = 50,
                        Name = "Alice",
                        Email = "blocked@test.com",
                    }
                );

            _nclRepo.Setup(x => x.IsContactBlocked(101)).ReturnsAsync(true);
            _nclRepo.Setup(x => x.IsCompanyBlocked(50)).ReturnsAsync(false);

            var ex = Assert.ThrowsAsync<InvalidOperationException>(() =>
                _createHandler.Handle(command)
            );

            Assert.That(ex!.Message, Is.EqualTo("Contact is on no-call list"));

            _leadRepo.Verify(x => x.Create(It.IsAny<Entities.Lead>()), Times.Never);
        }

        [Test]
        [TestCase(LeadStatus.Contacted, LeadStatus.Qualified)]
        [TestCase(LeadStatus.Contacted, LeadStatus.Lost)]
        [TestCase(LeadStatus.Qualified, LeadStatus.Won)]
        [TestCase(LeadStatus.Qualified, LeadStatus.Lost)]
        public async Task UpdateLeadStatus_ValidTransitions_Succeed(LeadStatus from, LeadStatus to)
        {
            _leadRepo
                .Setup(x => x.GetById(5))
                .ReturnsAsync(
                    new Entities.Lead
                    {
                        Id = 5,
                        SalesRepId = 2,
                        Status = from,
                    }
                );

            await _updateHandler.Handle(new UpdateLeadStatusCommand(5, to));

            _leadRepo.Verify(x => x.UpdateStatus(5, to), Times.Once);
        }

        [Test]
        public void UpdateLeadStatus_InvalidTransition_Throws()
        {
            _leadRepo
                .Setup(x => x.GetById(5))
                .ReturnsAsync(
                    new Entities.Lead
                    {
                        Id = 5,
                        SalesRepId = 2,
                        Status = LeadStatus.Contacted,
                    }
                );

            var ex = Assert.ThrowsAsync<InvalidOperationException>(async () =>
                await _updateHandler.Handle(new UpdateLeadStatusCommand(5, LeadStatus.Won))
            );

            Assert.That(ex!.Message, Is.EqualTo("Invalid status transition from Contacted to Won"));

            _leadRepo.Verify(
                x => x.UpdateStatus(It.IsAny<long>(), It.IsAny<LeadStatus>()),
                Times.Never
            );
        }
    }
}
