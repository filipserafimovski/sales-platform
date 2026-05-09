using Microsoft.Extensions.Logging;
using Moq;
using SalesPlatform.Application.Abstractions.Auth;
using SalesPlatform.Application.Abstractions.BackgroundJobs;
using SalesPlatform.Application.Abstractions.Caching;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.Common.Caching;
using SalesPlatform.Application.Common.Pagination;
using SalesPlatform.Application.Contacts.DTOs;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Application.Leads.Commands;
using SalesPlatform.Application.Leads.DTOs;
using SalesPlatform.Application.Leads.Handlers;
using SalesPlatform.Application.Leads.Queries;
using SalesPlatform.Domain.Entities;
using SalesPlatform.Domain.Enums;

namespace SalesPlatform.Application.Tests.Leads
{
    [TestFixture]
    public class LeadHandlersTests
    {
        private Mock<IRepository> _repo = null!;
        private Mock<ICurrentUser> _currentUser = null!;
        private Mock<ILeadRepository> _leadRepo = null!;
        private Mock<IContactRepository> _contactRepo = null!;
        private Mock<ICompanyRepository> _companyRepo = null!;
        private Mock<INoCallListRepository> _nclRepo = null!;
        private Mock<IEmployeeRepository> _employeeRepo = null!;
        private Mock<IFollowUpRepository> _followUpRepo = null!;
        private Mock<IOrderRepository> _orderRepo = null!;
        private Mock<IOrderItemRepository> _orderItemRepo = null!;
        private Mock<IAnalyticsRepository> _analyticsRepo = null!;
        private Mock<ICache> _cache = null!;
        private Mock<IUnitOfWork> _unitOfWork = null!;
        private Mock<IBackgroundJobScheduler> _scheduler = null!;
        private CreateLeadHandler _createHandler = null!;
        private UpdateLeadStatusHandler _updateHandler = null!;
        private SoftDeleteLeadHandler _deleteHandler = null!;
        private RestoreLeadHandler _restoreHandler = null!;
        private HardDeleteLeadHandler _hardDeleteHandler = null!;
        private GetLeadByIdHandler _getByIdHandler = null!;
        private GetLeadsByContactIdHandler _getByContactIdHandler = null!;
        private GetContactLeadHistoryHandler _getContactLeadHistoryHandler = null!;
        private GetLeadsBySalesRepIdHandler _getBySalesRepIdHandler = null!;
        private GetSoftDeletedLeadsHandler _getSoftDeletedHandler = null!;

        [SetUp]
        public void SetUp()
        {
            _currentUser = new Mock<ICurrentUser>();
            _currentUser.SetupGet(x => x.Role).Returns(EmployeeRole.Admin);

            _leadRepo = new Mock<ILeadRepository>();
            _leadRepo
                .Setup(x => x.Create(It.IsAny<Lead>(), CancellationToken.None))
                .ReturnsAsync(101L);

            _contactRepo = new Mock<IContactRepository>();
            _contactRepo
                .Setup(x => x.GetByEmail("a@test.com", CancellationToken.None))
                .ReturnsAsync(new Contact() { Id = 5, CompanyId = 1 });
            _contactRepo
                .Setup(x =>
                    x.ExistsSoftDeletedByEmail(It.IsAny<string>(), It.IsAny<CancellationToken>())
                )
                .ReturnsAsync(false);

            _companyRepo = new Mock<ICompanyRepository>();
            _companyRepo
                .Setup(x =>
                    x.ExistsSoftDeletedByNameAndIndustry(
                        It.IsAny<string>(),
                        It.IsAny<CompanyIndustry>(),
                        It.IsAny<string?>(),
                        It.IsAny<CancellationToken>()
                    )
                )
                .ReturnsAsync(false);

            _nclRepo = new Mock<INoCallListRepository>();
            _nclRepo
                .Setup(x => x.IsContactBlocked(It.IsAny<long>(), CancellationToken.None))
                .ReturnsAsync(false);
            _nclRepo
                .Setup(x => x.IsCompanyBlocked(It.IsAny<long>(), CancellationToken.None))
                .ReturnsAsync(false);

            _employeeRepo = new Mock<IEmployeeRepository>();
            _employeeRepo
                .Setup(x => x.GetById(2, CancellationToken.None))
                .ReturnsAsync(new Employee { Id = 2, Role = EmployeeRole.SalesRep });
            _followUpRepo = new Mock<IFollowUpRepository>();
            _followUpRepo
                .Setup(x => x.Create(It.IsAny<FollowUp>(), CancellationToken.None))
                .ReturnsAsync(201L);
            _orderRepo = new Mock<IOrderRepository>();
            _orderItemRepo = new Mock<IOrderItemRepository>();
            _analyticsRepo = new Mock<IAnalyticsRepository>();
            _cache = new Mock<ICache>();
            _unitOfWork = new Mock<IUnitOfWork>();
            _unitOfWork
                .Setup(x => x.BeginTransactionAsync(CancellationToken.None))
                .Returns(Task.CompletedTask);
            _unitOfWork
                .Setup(x => x.CommitAsync(CancellationToken.None))
                .Returns(Task.CompletedTask);
            _unitOfWork.Setup(x => x.RollbackAsync()).Returns(Task.CompletedTask);
            _scheduler = new Mock<IBackgroundJobScheduler>();

            _repo = new Mock<IRepository>();
            _repo.Setup(x => x.Leads).Returns(_leadRepo.Object);
            _repo.Setup(x => x.Contacts).Returns(_contactRepo.Object);
            _repo.Setup(x => x.Companies).Returns(_companyRepo.Object);
            _repo.Setup(x => x.NoCallList).Returns(_nclRepo.Object);
            _repo.Setup(x => x.Employees).Returns(_employeeRepo.Object);
            _repo.Setup(x => x.FollowUps).Returns(_followUpRepo.Object);
            _repo.Setup(x => x.Orders).Returns(_orderRepo.Object);
            _repo.Setup(x => x.OrderItems).Returns(_orderItemRepo.Object);
            _repo.Setup(x => x.Analytics).Returns(_analyticsRepo.Object);

            _createHandler = new CreateLeadHandler(
                new Mock<ILogger<CreateLeadHandler>>().Object,
                _currentUser.Object,
                MockHelpers.MockUnitOfWork(),
                _repo.Object,
                _scheduler.Object
            );
            _updateHandler = new UpdateLeadStatusHandler(
                new Mock<ILogger<UpdateLeadStatusHandler>>().Object,
                _currentUser.Object,
                _repo.Object
            );
            _deleteHandler = new SoftDeleteLeadHandler(
                new Mock<ILogger<SoftDeleteLeadHandler>>().Object,
                _currentUser.Object,
                _unitOfWork.Object,
                _repo.Object
            );
            _restoreHandler = new RestoreLeadHandler(
                new Mock<ILogger<RestoreLeadHandler>>().Object,
                _currentUser.Object,
                _repo.Object
            );
            _hardDeleteHandler = new HardDeleteLeadHandler(
                new Mock<ILogger<HardDeleteLeadHandler>>().Object,
                _currentUser.Object,
                _cache.Object,
                _unitOfWork.Object,
                _repo.Object
            );
            _getByIdHandler = new GetLeadByIdHandler(
                new Mock<ILogger<GetLeadByIdHandler>>().Object,
                _currentUser.Object,
                _repo.Object
            );
            _getByContactIdHandler = new GetLeadsByContactIdHandler(
                new Mock<ILogger<GetLeadsByContactIdHandler>>().Object,
                _currentUser.Object,
                _repo.Object
            );
            _getContactLeadHistoryHandler = new GetContactLeadHistoryHandler(
                new Mock<ILogger<GetContactLeadHistoryHandler>>().Object,
                _currentUser.Object,
                _repo.Object
            );
            _getBySalesRepIdHandler = new GetLeadsBySalesRepIdHandler(
                new Mock<ILogger<GetLeadsBySalesRepIdHandler>>().Object,
                _currentUser.Object,
                _repo.Object
            );
            _getSoftDeletedHandler = new GetSoftDeletedLeadsHandler(
                new Mock<ILogger<GetSoftDeletedLeadsHandler>>().Object,
                _currentUser.Object,
                _repo.Object
            );
        }

        [Test]
        public async Task CreateLead_ReturnsId()
        {
            _contactRepo
                .Setup(x => x.GetById(5, CancellationToken.None))
                .ReturnsAsync(new Contact() { Id = 5 });

            _currentUser.Setup(x => x.EmployeeId).Returns(100L);

            var command = new CreateLeadCommand(
                "Alice",
                "a@test.com",
                null,
                "ACME",
                CompanyIndustry.Tech,
                DateTime.UtcNow.AddDays(1),
                "Initial callback",
                SalesRepId: 2
            );

            var result = await _createHandler.Handle(command, CancellationToken.None);

            _leadRepo.Verify(
                x =>
                    x.Create(
                        It.Is<Lead>(l => l.ContactId == 5 && l.SalesRepId == 2L),
                        CancellationToken.None
                    ),
                Times.Once
            );
            _followUpRepo.Verify(
                x =>
                    x.Create(
                        It.Is<FollowUp>(f =>
                            f.LeadId == 101L && f.AssignedTo == 2L && f.Notes == "Initial callback"
                        ),
                        CancellationToken.None
                    ),
                Times.Once
            );

            Assert.That(result, Is.EqualTo(101L));
        }

        [Test]
        public async Task UpdateLeadStatus_CallsRepo()
        {
            var lead = new Lead()
            {
                Id = 1,
                Status = LeadStatus.Contacted,
                CreatedAt = DateTime.UtcNow,
                SalesRepId = 2,
            };
            _leadRepo.Setup(x => x.GetById(1, CancellationToken.None, false)).ReturnsAsync(lead);

            var command = new UpdateLeadStatusCommand(1, LeadStatus.Qualified);
            await _updateHandler.Handle(command, CancellationToken.None);

            _leadRepo.Verify(
                x => x.UpdateStatus(1, LeadStatus.Qualified, CancellationToken.None),
                Times.Once
            );
        }

        [Test]
        public async Task SoftDeleteLead_SoftDeletesLeadAndRelatedDataInTransaction()
        {
            _leadRepo.Setup(x => x.SoftDelete(1, CancellationToken.None)).ReturnsAsync(1);
            _followUpRepo
                .Setup(x => x.SoftDeleteByLeadId(1, CancellationToken.None))
                .ReturnsAsync(2);
            _orderRepo.Setup(x => x.SoftDeleteByLeadId(1, CancellationToken.None)).ReturnsAsync(1);

            await _deleteHandler.Handle(new SoftDeleteLeadCommand(1), CancellationToken.None);

            _unitOfWork.Verify(x => x.BeginTransactionAsync(CancellationToken.None), Times.Once);
            _leadRepo.Verify(x => x.SoftDelete(1, CancellationToken.None), Times.Once);
            _followUpRepo.Verify(x => x.SoftDeleteByLeadId(1, CancellationToken.None), Times.Once);
            _orderRepo.Verify(x => x.SoftDeleteByLeadId(1, CancellationToken.None), Times.Once);
            _unitOfWork.Verify(x => x.CommitAsync(CancellationToken.None), Times.Once);
            _unitOfWork.Verify(x => x.RollbackAsync(), Times.Never);
        }

        [Test]
        public void SoftDeleteLead_ThrowsIfNotFound_AndRollsBack()
        {
            _leadRepo.Setup(x => x.SoftDelete(1, CancellationToken.None)).ReturnsAsync(0);
            var command = new SoftDeleteLeadCommand(1);

            Assert.ThrowsAsync<NotFoundException>(() =>
                _deleteHandler.Handle(command, CancellationToken.None)
            );
            _followUpRepo.Verify(
                x => x.SoftDeleteByLeadId(It.IsAny<long>(), It.IsAny<CancellationToken>()),
                Times.Never
            );
            _orderRepo.Verify(
                x => x.SoftDeleteByLeadId(It.IsAny<long>(), It.IsAny<CancellationToken>()),
                Times.Never
            );
            _unitOfWork.Verify(x => x.RollbackAsync(), Times.Once);
        }

        [Test]
        public async Task GetSoftDeletedLeads_PassesSearchToRepository()
        {
            _leadRepo
                .Setup(x => x.GetAll(1, 10, "Acme", CancellationToken.None, true))
                .ReturnsAsync(new PagedResult<LeadDto>([], 1, 10, 0));

            await _getSoftDeletedHandler.Handle(
                new GetSoftDeletedLeadsQuery(1, 10, "Acme"),
                CancellationToken.None
            );

            _leadRepo.Verify(
                x => x.GetAll(1, 10, "Acme", CancellationToken.None, true),
                Times.Once
            );
        }

        [Test]
        public async Task RestoreLead_RestoresSoftDeletedLead()
        {
            _leadRepo
                .Setup(x => x.GetById(1, CancellationToken.None, true))
                .ReturnsAsync(
                    new Lead
                    {
                        Id = 1,
                        ContactId = 2,
                        SalesRepId = 3,
                        Status = LeadStatus.Contacted,
                        CreatedAt = DateTime.UtcNow,
                    }
                );
            _contactRepo
                .Setup(x => x.GetById(2, CancellationToken.None, false))
                .ReturnsAsync(new Contact { Id = 2, CompanyId = 4 });
            _leadRepo.Setup(x => x.Restore(1, CancellationToken.None)).ReturnsAsync(1);

            await _restoreHandler.Handle(new RestoreLeadCommand(1), CancellationToken.None);

            _leadRepo.Verify(x => x.Restore(1, CancellationToken.None), Times.Once);
            _cache.Verify(
                x => x.RemoveByPrefixAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()),
                Times.Never
            );
        }

        [Test]
        public void RestoreLead_ThrowsIfContactIsSoftDeleted()
        {
            _leadRepo
                .Setup(x => x.GetById(1, CancellationToken.None, true))
                .ReturnsAsync(
                    new Lead
                    {
                        Id = 1,
                        ContactId = 2,
                        SalesRepId = 3,
                        Status = LeadStatus.Contacted,
                        CreatedAt = DateTime.UtcNow,
                    }
                );
            _contactRepo
                .Setup(x => x.GetById(2, CancellationToken.None, false))
                .ReturnsAsync((Contact?)null);

            Assert.ThrowsAsync<BusinessRuleException>(() =>
                _restoreHandler.Handle(new RestoreLeadCommand(1), CancellationToken.None)
            );

            _leadRepo.Verify(x => x.Restore(1, CancellationToken.None), Times.Never);
        }

        [Test]
        public async Task HardDeleteLead_HardDeletesLeadGraphInTransaction()
        {
            _leadRepo
                .Setup(x => x.GetById(1, CancellationToken.None, true))
                .ReturnsAsync(
                    new Lead
                    {
                        Id = 1,
                        ContactId = 2,
                        SalesRepId = 3,
                        Status = LeadStatus.Won,
                        CreatedAt = DateTime.UtcNow,
                    }
                );
            _orderItemRepo
                .Setup(x => x.HardDeleteByLeadId(1, CancellationToken.None))
                .ReturnsAsync(3);
            _orderRepo.Setup(x => x.HardDeleteByLeadId(1, CancellationToken.None)).ReturnsAsync(1);
            _followUpRepo
                .Setup(x => x.HardDeleteByLeadId(1, CancellationToken.None))
                .ReturnsAsync(2);
            _leadRepo.Setup(x => x.HardDelete(1, CancellationToken.None)).ReturnsAsync(1);

            await _hardDeleteHandler.Handle(new HardDeleteLeadCommand(1), CancellationToken.None);

            _unitOfWork.Verify(x => x.BeginTransactionAsync(CancellationToken.None), Times.Once);
            _leadRepo.Verify(x => x.GetById(1, CancellationToken.None, true), Times.Once);
            _orderItemRepo.Verify(x => x.HardDeleteByLeadId(1, CancellationToken.None), Times.Once);
            _orderRepo.Verify(x => x.HardDeleteByLeadId(1, CancellationToken.None), Times.Once);
            _followUpRepo.Verify(x => x.HardDeleteByLeadId(1, CancellationToken.None), Times.Once);
            _leadRepo.Verify(x => x.HardDelete(1, CancellationToken.None), Times.Once);
            _unitOfWork.Verify(x => x.CommitAsync(CancellationToken.None), Times.Once);
            _unitOfWork.Verify(x => x.RollbackAsync(), Times.Never);
            _cache.Verify(
                x => x.RemoveByPrefixAsync(CacheKeys.NoCallList, CancellationToken.None),
                Times.Never
            );
            _analyticsRepo.Verify(
                x =>
                    x.RebuildQuarterlyLeaderboard(
                        It.IsAny<DateTime>(),
                        It.IsAny<DateTime>(),
                        CancellationToken.None
                    ),
                Times.Once
            );
        }

        [Test]
        public void HardDeleteLead_ThrowsIfSoftDeletedLeadNotFound_AndRollsBack()
        {
            _leadRepo
                .Setup(x => x.GetById(1, CancellationToken.None, true))
                .ReturnsAsync((Lead?)null);

            Assert.ThrowsAsync<NotFoundException>(() =>
                _hardDeleteHandler.Handle(new HardDeleteLeadCommand(1), CancellationToken.None)
            );

            _orderItemRepo.Verify(
                x => x.HardDeleteByLeadId(It.IsAny<long>(), It.IsAny<CancellationToken>()),
                Times.Never
            );
            _leadRepo.Verify(
                x => x.HardDelete(It.IsAny<long>(), It.IsAny<CancellationToken>()),
                Times.Never
            );
            _unitOfWork.Verify(x => x.RollbackAsync(), Times.Once);
        }

        [Test]
        public async Task GetLeadById_ReturnsLead()
        {
            _leadRepo
                .Setup(x => x.GetById(1, CancellationToken.None, false))
                .ReturnsAsync(
                    new Lead()
                    {
                        Id = 1,
                        Status = LeadStatus.Contacted,
                        CreatedAt = DateTime.UtcNow,
                        SalesRepId = 2,
                    }
                );

            _leadRepo
                .Setup(x => x.GetDtoById(1, CancellationToken.None))
                .ReturnsAsync(new LeadDto(1, "", "", "", "", DateTime.UtcNow, ""));

            var result = await _getByIdHandler.Handle(
                new GetLeadByIdQuery(1),
                CancellationToken.None
            );

            Assert.That(result, Is.Not.Null);
            Assert.That(result.Id, Is.EqualTo(1));
        }

        [Test]
        public async Task GetLeadsByContactId_ReturnsList()
        {
            var list = new List<LeadDto>
            {
                new(1, "", "", "", "Contacted", DateTime.UtcNow, "John Doe"),
                new(2, "", "", "", "Contacted", DateTime.UtcNow, "John Wick"),
            };

            _leadRepo
                .Setup(x => x.GetByContactId(5, 1, 50, CancellationToken.None))
                .ReturnsAsync(new PagedResult<LeadDto>(list, 1, 50, list.Count));
            _contactRepo
                .Setup(x => x.GetById(5, CancellationToken.None, false))
                .ReturnsAsync(new Contact() { Id = 5 });

            var result = await _getByContactIdHandler.Handle(
                new GetLeadsByContactIdQuery(5, 1, 50),
                CancellationToken.None
            );

            Assert.Multiple(() =>
            {
                Assert.That(result.Items, Has.Count.EqualTo(2));
                Assert.That(result.TotalCount, Is.EqualTo(2));
                Assert.That(result.Items.Any(l => l.SalesRepName == "John Wick"));
            });
        }

        [Test]
        public async Task GetContactLeadHistory_ReturnsContactLeadTimeline()
        {
            var createdAt = DateTime.UtcNow.AddDays(-3);
            var completedAt = DateTime.UtcNow.AddDays(-1);
            var list = new List<ContactLeadHistoryDto>
            {
                new(1, 2, "John Doe", createdAt, completedAt, true),
            };

            _leadRepo
                .Setup(x => x.GetContactLeadHistory(5, 1, 10, CancellationToken.None))
                .ReturnsAsync(new PagedResult<ContactLeadHistoryDto>(list, 1, 10, list.Count));
            _contactRepo
                .Setup(x => x.GetById(5, CancellationToken.None, false))
                .ReturnsAsync(new Contact() { Id = 5 });

            var result = await _getContactLeadHistoryHandler.Handle(
                new GetContactLeadHistoryQuery(5, 1, 10),
                CancellationToken.None
            );

            Assert.Multiple(() =>
            {
                Assert.That(result.Items, Has.Count.EqualTo(1));
                Assert.That(result.Items[0].LeadId, Is.EqualTo(1));
                Assert.That(result.Items[0].SalesRepId, Is.EqualTo(2));
                Assert.That(result.Items[0].SalesRepName, Is.EqualTo("John Doe"));
                Assert.That(result.Items[0].CreatedAt, Is.EqualTo(createdAt));
                Assert.That(result.Items[0].LastCompletedFollowUpAt, Is.EqualTo(completedAt));
                Assert.That(result.Items[0].IsWon, Is.True);
            });
        }

        [Test]
        public async Task GetLeadsBySalesRepId_ReturnsList()
        {
            var list = new List<LeadDto>
            {
                new(1, "", "", "", "Contacted", DateTime.UtcNow, "John Doe"),
                new(2, "", "", "", "Contacted", DateTime.UtcNow, "John Doe"),
            };

            _leadRepo
                .Setup(x => x.GetBySalesRepId(2, 1, 50, null, CancellationToken.None))
                .ReturnsAsync(new PagedResult<LeadDto>(list, 1, 50, list.Count));
            _employeeRepo
                .Setup(x => x.GetById(2, CancellationToken.None))
                .ReturnsAsync(new Employee() { Id = 2 });

            var result = await _getBySalesRepIdHandler.Handle(
                new GetLeadsBySalesRepIdQuery(2, 1, 50),
                CancellationToken.None
            );

            Assert.Multiple(() =>
            {
                Assert.That(result.Items, Has.Count.EqualTo(2));
                Assert.That(result.TotalCount, Is.EqualTo(2));
                Assert.That(result.Items.All(l => l.SalesRepName == "John Doe"));
            });
        }

        [Test]
        public async Task GetLeadsBySalesRepId_ManagerCanReadDirectReport()
        {
            _currentUser.SetupGet(x => x.Role).Returns(EmployeeRole.SalesManager);
            _currentUser.SetupGet(x => x.EmployeeId).Returns(10);

            var list = new List<LeadDto>
            {
                new(1, "", "", "", "Contacted", DateTime.UtcNow, "John Doe"),
            };

            _leadRepo
                .Setup(x => x.GetBySalesRepId(2, 1, 50, null, CancellationToken.None))
                .ReturnsAsync(new PagedResult<LeadDto>(list, 1, 50, list.Count));
            _employeeRepo
                .Setup(x => x.GetById(2, CancellationToken.None))
                .ReturnsAsync(
                    new Employee()
                    {
                        Id = 2,
                        Role = EmployeeRole.SalesRep,
                        ManagerId = 10,
                    }
                );
            _employeeRepo
                .Setup(x => x.IsManagedBy(2, 10, CancellationToken.None))
                .ReturnsAsync(true);

            var result = await _getBySalesRepIdHandler.Handle(
                new GetLeadsBySalesRepIdQuery(2, 1, 50),
                CancellationToken.None
            );

            Assert.That(result.Items, Has.Count.EqualTo(1));
        }

        [Test]
        public async Task GetLeadsBySalesRepId_PassesSearchToRepository()
        {
            var list = new List<LeadDto>
            {
                new(1, "Alice", "alice@test.com", "Acme", "Contacted", DateTime.UtcNow, "John Doe"),
            };

            _leadRepo
                .Setup(x => x.GetBySalesRepId(2, 1, 50, "Acme", CancellationToken.None))
                .ReturnsAsync(new PagedResult<LeadDto>(list, 1, 50, list.Count));
            _employeeRepo
                .Setup(x => x.GetById(2, CancellationToken.None))
                .ReturnsAsync(new Employee() { Id = 2 });

            var result = await _getBySalesRepIdHandler.Handle(
                new GetLeadsBySalesRepIdQuery(2, 1, 50, "Acme"),
                CancellationToken.None
            );

            Assert.Multiple(() =>
            {
                Assert.That(result.Items, Has.Count.EqualTo(1));
                Assert.That(result.Items[0].CompanyName, Is.EqualTo("Acme"));
            });
        }

        [Test]
        public void CreateLead_AdminWithoutSalesRepId_Throws()
        {
            _currentUser.Setup(x => x.EmployeeId).Returns(100L);

            var command = new CreateLeadCommand(
                "Alice",
                "a@test.com",
                null,
                "ACME",
                CompanyIndustry.Tech,
                DateTime.UtcNow.AddDays(1),
                "Initial callback"
            );

            Assert.ThrowsAsync<BusinessRuleException>(() =>
                _createHandler.Handle(command, CancellationToken.None)
            );
        }

        [Test]
        public async Task CreateLead_WithExistingContact_Succeeds()
        {
            var existingContact = new Contact
            {
                Id = 5,
                CompanyId = 10,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = 1,
                Name = "Alice",
                Email = "alice@test.com",
            };

            _contactRepo
                .Setup(x => x.GetByEmail("alice@test.com", CancellationToken.None))
                .ReturnsAsync(existingContact);

            _contactRepo
                .Setup(x => x.GetById(5, CancellationToken.None, false))
                .ReturnsAsync(existingContact);

            _currentUser.Setup(x => x.EmployeeId).Returns(2L);

            var command = new CreateLeadCommand(
                Name: "Alice",
                Email: "alice@test.com",
                Phone: null,
                CompanyName: "ACME",
                CompanyIndustry.Tech,
                InitialFollowUpDueAt: DateTime.UtcNow.AddDays(1),
                InitialFollowUpNotes: "Initial callback",
                SalesRepId: 2
            );

            var result = await _createHandler.Handle(command, CancellationToken.None);

            _leadRepo.Verify(
                x =>
                    x.Create(
                        It.Is<Lead>(l => l.ContactId == 5 && l.SalesRepId == 2),
                        CancellationToken.None
                    ),
                Times.Once
            );

            Assert.That(result, Is.EqualTo(101L));
        }

        [Test]
        public async Task CreateLead_WithNewContactAndCompany_CreatesBoth()
        {
            _contactRepo
                .Setup(x => x.GetByEmail("new@test.com", CancellationToken.None))
                .ReturnsAsync((Contact?)null);

            _companyRepo
                .Setup(x =>
                    x.GetByNameAndIndustry(
                        "NewCo",
                        CompanyIndustry.Finance,
                        null,
                        CancellationToken.None
                    )
                )
                .ReturnsAsync((Company?)null);

            _companyRepo
                .Setup(x => x.Create(It.IsAny<Company>(), CancellationToken.None))
                .Callback<Company, CancellationToken>((c, _) => c.Id = 99)
                .ReturnsAsync(99L);

            _contactRepo
                .Setup(x => x.Create(It.IsAny<Contact>(), CancellationToken.None))
                .Callback<Contact, CancellationToken>((c, _) => c.Id = 100)
                .ReturnsAsync(100L);

            _leadRepo
                .Setup(x => x.Create(It.IsAny<Lead>(), CancellationToken.None))
                .ReturnsAsync(101L);

            var command = new CreateLeadCommand(
                Name: "Bob",
                Email: "new@test.com",
                Phone: "555-123-4567 x123",
                CompanyName: "NewCo",
                CompanyIndustry.Finance,
                InitialFollowUpDueAt: DateTime.UtcNow.AddDays(1),
                InitialFollowUpNotes: "Initial callback",
                SalesRepId: 2
            );

            var result = await _createHandler.Handle(command, CancellationToken.None);

            _companyRepo.Verify(
                x => x.Create(It.Is<Company>(c => c.Name == "NewCo"), CancellationToken.None),
                Times.Once
            );
            _contactRepo.Verify(
                x =>
                    x.Create(
                        It.Is<Contact>(c =>
                            c.Email == "new@test.com"
                            && c.CompanyId == 99
                            && c.Phone == "+15551234567 ext 123"
                        ),
                        CancellationToken.None
                    ),
                Times.Once
            );
            _leadRepo.Verify(x => x.Create(It.IsAny<Lead>(), CancellationToken.None), Times.Once);

            Assert.That(result, Is.EqualTo(101L));
        }

        [Test]
        public void CreateLead_WithInvalidPhone_ThrowsBeforeCreatingContact()
        {
            var command = new CreateLeadCommand(
                Name: "Bob",
                Email: "new@test.com",
                Phone: "mint",
                CompanyName: "NewCo",
                CompanyIndustry.Finance,
                InitialFollowUpDueAt: DateTime.UtcNow.AddDays(1),
                InitialFollowUpNotes: "Initial callback",
                SalesRepId: 2
            );

            var ex = Assert.ThrowsAsync<ArgumentException>(() =>
                _createHandler.Handle(command, CancellationToken.None)
            );

            Assert.That(ex!.Message, Does.Contain("phone"));
            _contactRepo.Verify(
                x => x.Create(It.IsAny<Contact>(), It.IsAny<CancellationToken>()),
                Times.Never
            );
            _leadRepo.Verify(
                x => x.Create(It.IsAny<Lead>(), It.IsAny<CancellationToken>()),
                Times.Never
            );
        }

        [Test]
        public void CreateLead_WithSoftDeletedContact_ThrowsBeforeCreating()
        {
            _contactRepo
                .Setup(x => x.GetByEmail("deleted-contact@test.com", CancellationToken.None))
                .ReturnsAsync((Contact?)null);
            _contactRepo
                .Setup(x =>
                    x.ExistsSoftDeletedByEmail("deleted-contact@test.com", CancellationToken.None)
                )
                .ReturnsAsync(true);

            var command = new CreateLeadCommand(
                Name: "Deleted Contact",
                Email: "deleted-contact@test.com",
                Phone: null,
                CompanyName: "AnyCo",
                CompanyIndustry.Tech,
                InitialFollowUpDueAt: DateTime.UtcNow.AddDays(1),
                InitialFollowUpNotes: "Initial callback",
                SalesRepId: 2
            );

            var exception = Assert.ThrowsAsync<SoftDeletedLeadTargetException>(() =>
                _createHandler.Handle(command, CancellationToken.None)
            );

            Assert.That(
                exception!.Message,
                Is.EqualTo(SoftDeletedLeadTargetException.ErrorMessage)
            );
            _companyRepo.Verify(
                x =>
                    x.ExistsSoftDeletedByNameAndIndustry(
                        It.IsAny<string>(),
                        It.IsAny<CompanyIndustry>(),
                        It.IsAny<string?>(),
                        It.IsAny<CancellationToken>()
                    ),
                Times.Never
            );
            _contactRepo.Verify(
                x => x.Create(It.IsAny<Contact>(), It.IsAny<CancellationToken>()),
                Times.Never
            );
            _leadRepo.Verify(
                x => x.Create(It.IsAny<Lead>(), It.IsAny<CancellationToken>()),
                Times.Never
            );
        }

        [Test]
        public void CreateLead_WithSoftDeletedCompany_ThrowsBeforeCreating()
        {
            _contactRepo
                .Setup(x => x.GetByEmail("new-at-deleted-company@test.com", CancellationToken.None))
                .ReturnsAsync((Contact?)null);
            _companyRepo
                .Setup(x =>
                    x.ExistsSoftDeletedByNameAndIndustry(
                        "DeletedCo",
                        CompanyIndustry.Other,
                        "Utilities",
                        CancellationToken.None
                    )
                )
                .ReturnsAsync(true);

            var command = new CreateLeadCommand(
                Name: "New Contact",
                Email: "new-at-deleted-company@test.com",
                Phone: null,
                CompanyName: "DeletedCo",
                CompanyIndustry: CompanyIndustry.Other,
                InitialFollowUpDueAt: DateTime.UtcNow.AddDays(1),
                InitialFollowUpNotes: "Initial callback",
                SalesRepId: 2,
                CompanyCustomIndustryName: "  Utilities  "
            );

            var exception = Assert.ThrowsAsync<SoftDeletedLeadTargetException>(() =>
                _createHandler.Handle(command, CancellationToken.None)
            );

            Assert.That(
                exception!.Message,
                Is.EqualTo(SoftDeletedLeadTargetException.ErrorMessage)
            );
            _companyRepo.Verify(
                x =>
                    x.GetByNameAndIndustry(
                        It.IsAny<string>(),
                        It.IsAny<CompanyIndustry>(),
                        It.IsAny<string?>(),
                        It.IsAny<CancellationToken>()
                    ),
                Times.Never
            );
            _companyRepo.Verify(
                x => x.Create(It.IsAny<Company>(), It.IsAny<CancellationToken>()),
                Times.Never
            );
            _contactRepo.Verify(
                x => x.Create(It.IsAny<Contact>(), It.IsAny<CancellationToken>()),
                Times.Never
            );
            _leadRepo.Verify(
                x => x.Create(It.IsAny<Lead>(), It.IsAny<CancellationToken>()),
                Times.Never
            );
        }

        [Test]
        public async Task CreateLead_WithOtherIndustry_CreatesCompanyWithCustomIndustry()
        {
            _contactRepo
                .Setup(x => x.GetByEmail("custom@test.com", CancellationToken.None))
                .ReturnsAsync((Contact?)null);

            _companyRepo
                .Setup(x =>
                    x.GetByNameAndIndustry(
                        "CustomCo",
                        CompanyIndustry.Other,
                        "Biotechnology",
                        CancellationToken.None
                    )
                )
                .ReturnsAsync((Company?)null);

            _companyRepo
                .Setup(x => x.Create(It.IsAny<Company>(), CancellationToken.None))
                .Callback<Company, CancellationToken>((c, _) => c.Id = 99)
                .ReturnsAsync(99L);

            _contactRepo
                .Setup(x => x.Create(It.IsAny<Contact>(), CancellationToken.None))
                .Callback<Contact, CancellationToken>((c, _) => c.Id = 100)
                .ReturnsAsync(100L);

            var command = new CreateLeadCommand(
                Name: "Bob",
                Email: "custom@test.com",
                Phone: "(555) 123-4567",
                CompanyName: "CustomCo",
                CompanyIndustry: CompanyIndustry.Other,
                InitialFollowUpDueAt: DateTime.UtcNow.AddDays(1),
                InitialFollowUpNotes: "Initial callback",
                SalesRepId: 2,
                CompanyCustomIndustryName: "  Biotechnology  "
            );

            var result = await _createHandler.Handle(command, CancellationToken.None);

            _companyRepo.Verify(
                x =>
                    x.Create(
                        It.Is<Company>(c =>
                            c.Name == "CustomCo"
                            && c.Industry == CompanyIndustry.Other
                            && c.CustomIndustryName == "Biotechnology"
                        ),
                        CancellationToken.None
                    ),
                Times.Once
            );
            _contactRepo.Verify(
                x =>
                    x.Create(
                        It.Is<Contact>(c => c.Email == "custom@test.com" && c.CompanyId == 99),
                        CancellationToken.None
                    ),
                Times.Once
            );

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
                CompanyIndustry.Tech,
                DateTime.UtcNow.AddDays(1),
                "Initial callback",
                SalesRepId: 2
            );

            _contactRepo
                .Setup(x => x.GetByEmail("blocked@test.com", CancellationToken.None))
                .ReturnsAsync((Contact?)null);

            _companyRepo
                .Setup(x =>
                    x.GetByNameAndIndustry(
                        "BlockedCo",
                        CompanyIndustry.Tech,
                        null,
                        CancellationToken.None
                    )
                )
                .ReturnsAsync((Company?)null);

            _companyRepo
                .Setup(x => x.Create(It.IsAny<Company>(), CancellationToken.None))
                .ReturnsAsync(50L);

            _contactRepo
                .Setup(x => x.Create(It.IsAny<Contact>(), CancellationToken.None))
                .Callback<Contact, CancellationToken>((c, _) => c.Id = 101)
                .ReturnsAsync(101L);

            _contactRepo
                .Setup(x => x.GetById(101, CancellationToken.None))
                .ReturnsAsync(new Contact() { Id = 101 });

            _contactRepo
                .Setup(x => x.GetDtoById(101, CancellationToken.None))
                .ReturnsAsync(
                    new ContactDto(101, "Alice", "blocked@test.com", null, "", DateTime.UtcNow)
                );

            _nclRepo.Setup(x => x.IsContactBlocked(101, CancellationToken.None)).ReturnsAsync(true);
            _nclRepo.Setup(x => x.IsCompanyBlocked(50, CancellationToken.None)).ReturnsAsync(false);

            var ex = Assert.ThrowsAsync<BusinessRuleException>(() =>
                _createHandler.Handle(command, CancellationToken.None)
            );

            Assert.That(ex!.Message, Is.EqualTo("Contact is on no-call list"));

            _leadRepo.Verify(x => x.Create(It.IsAny<Lead>(), CancellationToken.None), Times.Never);
        }

        [Test]
        public void CreateLead_ThrowsIfCompanyOnNoCallList()
        {
            var contact = new Contact
            {
                Id = 101,
                Name = "Alice",
                Email = "blocked-company@test.com",
                CompanyId = 50,
                CreatedAt = DateTime.UtcNow,
            };

            _contactRepo
                .Setup(x => x.GetByEmail("blocked-company@test.com", CancellationToken.None))
                .ReturnsAsync(contact);

            _nclRepo
                .Setup(x => x.IsContactBlocked(101, CancellationToken.None))
                .ReturnsAsync(false);
            _nclRepo.Setup(x => x.IsCompanyBlocked(50, CancellationToken.None)).ReturnsAsync(true);

            var command = new CreateLeadCommand(
                "Alice",
                "blocked-company@test.com",
                null,
                "BlockedCo",
                CompanyIndustry.Tech,
                DateTime.UtcNow.AddDays(1),
                "Initial callback",
                SalesRepId: 2
            );

            var ex = Assert.ThrowsAsync<BusinessRuleException>(() =>
                _createHandler.Handle(command, CancellationToken.None)
            );

            Assert.That(ex!.Message, Is.EqualTo("Company is on no-call list"));

            _leadRepo.Verify(x => x.Create(It.IsAny<Lead>(), CancellationToken.None), Times.Never);
            _followUpRepo.Verify(
                x => x.Create(It.IsAny<FollowUp>(), CancellationToken.None),
                Times.Never
            );
        }

        [Test]
        [TestCase(LeadStatus.Contacted, LeadStatus.Qualified)]
        [TestCase(LeadStatus.Contacted, LeadStatus.Lost)]
        [TestCase(LeadStatus.Qualified, LeadStatus.Won)]
        [TestCase(LeadStatus.Qualified, LeadStatus.Lost)]
        public async Task UpdateLeadStatus_ValidTransitions_Succeed(LeadStatus from, LeadStatus to)
        {
            _leadRepo
                .Setup(x => x.GetById(5, CancellationToken.None, false))
                .ReturnsAsync(
                    new Lead
                    {
                        Id = 5,
                        SalesRepId = 2,
                        Status = from,
                        CreatedAt = DateTime.UtcNow,
                    }
                );

            await _updateHandler.Handle(new UpdateLeadStatusCommand(5, to), CancellationToken.None);

            _leadRepo.Verify(x => x.UpdateStatus(5, to, CancellationToken.None), Times.Once);
        }

        [Test]
        public void UpdateLeadStatus_InvalidTransition_Throws()
        {
            _leadRepo
                .Setup(x => x.GetById(5, CancellationToken.None, false))
                .ReturnsAsync(
                    new Lead
                    {
                        Id = 5,
                        SalesRepId = 2,
                        Status = LeadStatus.Contacted,
                        CreatedAt = DateTime.UtcNow,
                    }
                );

            var ex = Assert.ThrowsAsync<InvalidOperationException>(async () =>
                await _updateHandler.Handle(
                    new UpdateLeadStatusCommand(5, LeadStatus.Won),
                    CancellationToken.None
                )
            );

            Assert.That(ex!.Message, Is.EqualTo("Invalid status transition from Contacted to Won"));

            _leadRepo.Verify(
                x =>
                    x.UpdateStatus(
                        It.IsAny<long>(),
                        It.IsAny<LeadStatus>(),
                        CancellationToken.None
                    ),
                Times.Never
            );
        }
    }
}
