using Microsoft.Extensions.Logging;
using Moq;
using SalesPlatform.Application.Abstractions.Auth;
using SalesPlatform.Application.Abstractions.Caching;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.Common.Caching;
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
        private Mock<ILeadRepository> _leadRepo = null!;
        private Mock<IFollowUpRepository> _followUpRepo = null!;
        private Mock<IOrderRepository> _orderRepo = null!;
        private Mock<IOrderItemRepository> _orderItemRepo = null!;
        private Mock<INoCallListRepository> _nclRepo = null!;
        private Mock<IAnalyticsRepository> _analyticsRepo = null!;
        private Mock<ICache> _cache = null!;
        private Mock<IUnitOfWork> _unitOfWork = null!;

        private CreateContactHandler _createHandler = null!;
        private UpdateContactHandler _updateHandler = null!;
        private SoftDeleteContactHandler _deleteHandler = null!;
        private RestoreContactHandler _restoreHandler = null!;
        private HardDeleteContactHandler _hardDeleteHandler = null!;
        private GetContactByIdHandler _getByIdHandler = null!;
        private GetContactsByCompanyIdHandler _getByCompanyIdHandler = null!;
        private GetSoftDeletedContactsHandler _getSoftDeletedHandler = null!;

        [SetUp]
        public void SetUp()
        {
            _currentUser = new Mock<ICurrentUser>();
            _currentUser.Setup(x => x.Role).Returns(EmployeeRole.Admin);

            _repo = new Mock<IRepository>();
            _contactRepo = new Mock<IContactRepository>();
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
            _leadRepo = new Mock<ILeadRepository>();
            _followUpRepo = new Mock<IFollowUpRepository>();
            _orderRepo = new Mock<IOrderRepository>();
            _orderItemRepo = new Mock<IOrderItemRepository>();
            _nclRepo = new Mock<INoCallListRepository>();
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

            _repo.SetupGet(x => x.Contacts).Returns(_contactRepo.Object);
            _repo.SetupGet(x => x.Companies).Returns(_companyRepo.Object);
            _repo.SetupGet(x => x.Leads).Returns(_leadRepo.Object);
            _repo.SetupGet(x => x.FollowUps).Returns(_followUpRepo.Object);
            _repo.SetupGet(x => x.Orders).Returns(_orderRepo.Object);
            _repo.SetupGet(x => x.OrderItems).Returns(_orderItemRepo.Object);
            _repo.SetupGet(x => x.NoCallList).Returns(_nclRepo.Object);
            _repo.SetupGet(x => x.Analytics).Returns(_analyticsRepo.Object);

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
            _deleteHandler = new SoftDeleteContactHandler(
                new Mock<ILogger<SoftDeleteContactHandler>>().Object,
                _currentUser.Object,
                _cache.Object,
                _unitOfWork.Object,
                _repo.Object
            );
            _restoreHandler = new RestoreContactHandler(
                new Mock<ILogger<RestoreContactHandler>>().Object,
                _currentUser.Object,
                _repo.Object
            );
            _hardDeleteHandler = new HardDeleteContactHandler(
                new Mock<ILogger<HardDeleteContactHandler>>().Object,
                _currentUser.Object,
                _cache.Object,
                _unitOfWork.Object,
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
            _getSoftDeletedHandler = new GetSoftDeletedContactsHandler(
                new Mock<ILogger<GetSoftDeletedContactsHandler>>().Object,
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
                "(555) 123-4567"
            );

            _contactRepo
                .Setup(x => x.Create(It.IsAny<Contact>(), CancellationToken.None))
                .ReturnsAsync(42L);

            var result = await _createHandler.Handle(command, CancellationToken.None);

            _contactRepo.Verify(
                x =>
                    x.Create(
                        It.Is<Contact>(c =>
                            c.Name == "Alice"
                            && c.Email == "alice@test.com"
                            && c.Phone == "+15551234567"
                        ),
                        CancellationToken.None
                    ),
                Times.Once
            );

            Assert.That(result, Is.EqualTo(42L));
        }

        [Test]
        public void CreateContact_WithInvalidPhone_ThrowsBeforeCreating()
        {
            var command = new CreateContactCommand(
                "ACME",
                CompanyIndustry.Tech,
                "Alice",
                "alice@test.com",
                "mint"
            );

            var ex = Assert.ThrowsAsync<ArgumentException>(() =>
                _createHandler.Handle(command, CancellationToken.None)
            );

            Assert.That(ex!.Message, Does.Contain("phone"));
            _companyRepo.Verify(
                x => x.Create(It.IsAny<Company>(), It.IsAny<CancellationToken>()),
                Times.Never
            );
            _contactRepo.Verify(
                x => x.Create(It.IsAny<Contact>(), It.IsAny<CancellationToken>()),
                Times.Never
            );
        }

        [Test]
        public async Task CreateContact_WithOtherIndustry_CreatesCompanyWithCustomIndustry()
        {
            var command = new CreateContactCommand(
                "ACME",
                CompanyIndustry.Other,
                "Alice",
                "alice-other@test.com",
                "(555) 123-4567",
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
        public void CreateContact_WithSoftDeletedCompany_ThrowsBeforeCreating()
        {
            _contactRepo
                .Setup(x => x.GetByEmail("alice-deleted-company@test.com", CancellationToken.None))
                .ReturnsAsync((Contact?)null);
            _companyRepo
                .Setup(x =>
                    x.ExistsSoftDeletedByNameAndIndustry(
                        "ACME",
                        CompanyIndustry.Other,
                        "Utilities",
                        CancellationToken.None
                    )
                )
                .ReturnsAsync(true);

            var command = new CreateContactCommand(
                "ACME",
                CompanyIndustry.Other,
                "Alice",
                "alice-deleted-company@test.com",
                "(555) 123-4567",
                "  Utilities  "
            );

            var exception = Assert.ThrowsAsync<SoftDeletedCompanyExistsException>(() =>
                _createHandler.Handle(command, CancellationToken.None)
            );

            Assert.That(
                exception!.Message,
                Is.EqualTo(SoftDeletedCompanyExistsException.ErrorMessage)
            );
            _companyRepo.Verify(
                x => x.Create(It.IsAny<Company>(), It.IsAny<CancellationToken>()),
                Times.Never
            );
            _contactRepo.Verify(
                x => x.Create(It.IsAny<Contact>(), It.IsAny<CancellationToken>()),
                Times.Never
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
        public async Task GetSoftDeletedContacts_PassesSearchToRepository()
        {
            _contactRepo
                .Setup(x => x.GetAll(1, 10, "Alice", CancellationToken.None, true))
                .ReturnsAsync(new PagedResult<ContactDto>([], 1, 10, 0));

            await _getSoftDeletedHandler.Handle(
                new GetSoftDeletedContactsQuery(1, 10, "Alice"),
                CancellationToken.None
            );

            _contactRepo.Verify(
                x => x.GetAll(1, 10, "Alice", CancellationToken.None, true),
                Times.Once
            );
        }

        [Test]
        public void UpdateContact_ThrowsIfNotFound()
        {
            _contactRepo
                .Setup(x => x.GetById(1, CancellationToken.None))
                .ReturnsAsync((Contact?)null);

            var command = new UpdateContactCommand(
                1,
                "NewName",
                "email@test.com",
                "(555) 123-4567",
                null
            );

            Assert.ThrowsAsync<NotFoundException>(() =>
                _updateHandler.Handle(command, CancellationToken.None)
            );
        }

        [Test]
        public async Task UpdateContact_NormalizesPhoneBeforeSaving()
        {
            _contactRepo
                .Setup(x => x.Update(It.IsAny<Contact>(), CancellationToken.None))
                .ReturnsAsync(1);

            var command = new UpdateContactCommand(
                1,
                "NewName",
                "email@test.com",
                "555-123-4567 x123",
                null
            );

            await _updateHandler.Handle(command, CancellationToken.None);

            _contactRepo.Verify(
                x =>
                    x.Update(
                        It.Is<Contact>(c => c.Phone == "+15551234567 ext 123"),
                        CancellationToken.None
                    ),
                Times.Once
            );
        }

        [Test]
        public async Task SoftDeleteContact_SoftDeletesContactAndRelatedLeadGraphsInTransaction()
        {
            _leadRepo
                .Setup(x => x.GetIdsByContactId(1, CancellationToken.None))
                .ReturnsAsync([10, 11]);
            _nclRepo.Setup(x => x.HardDeleteByContactId(1, CancellationToken.None)).ReturnsAsync(1);
            _contactRepo.Setup(x => x.SoftDelete(1, CancellationToken.None)).ReturnsAsync(1);
            _leadRepo.Setup(x => x.SoftDelete(10, CancellationToken.None)).ReturnsAsync(1);
            _leadRepo.Setup(x => x.SoftDelete(11, CancellationToken.None)).ReturnsAsync(1);
            _followUpRepo
                .Setup(x => x.SoftDeleteByLeadId(10, CancellationToken.None))
                .ReturnsAsync(2);
            _followUpRepo
                .Setup(x => x.SoftDeleteByLeadId(11, CancellationToken.None))
                .ReturnsAsync(1);
            _orderRepo.Setup(x => x.SoftDeleteByLeadId(10, CancellationToken.None)).ReturnsAsync(1);
            _orderRepo.Setup(x => x.SoftDeleteByLeadId(11, CancellationToken.None)).ReturnsAsync(0);

            await _deleteHandler.Handle(new SoftDeleteContactCommand(1), CancellationToken.None);

            _unitOfWork.Verify(x => x.BeginTransactionAsync(CancellationToken.None), Times.Once);
            _contactRepo.Verify(x => x.SoftDelete(1, CancellationToken.None), Times.Once);
            _leadRepo.Verify(x => x.SoftDelete(10, CancellationToken.None), Times.Once);
            _leadRepo.Verify(x => x.SoftDelete(11, CancellationToken.None), Times.Once);
            _followUpRepo.Verify(x => x.SoftDeleteByLeadId(10, CancellationToken.None), Times.Once);
            _followUpRepo.Verify(x => x.SoftDeleteByLeadId(11, CancellationToken.None), Times.Once);
            _orderRepo.Verify(x => x.SoftDeleteByLeadId(10, CancellationToken.None), Times.Once);
            _orderRepo.Verify(x => x.SoftDeleteByLeadId(11, CancellationToken.None), Times.Once);
            _unitOfWork.Verify(x => x.CommitAsync(CancellationToken.None), Times.Once);
            _cache.Verify(
                x => x.RemoveByPrefixAsync(CacheKeys.NoCallList, CancellationToken.None),
                Times.Once
            );
            _unitOfWork.Verify(x => x.RollbackAsync(), Times.Never);
        }

        [Test]
        public void SoftDeleteContact_ThrowsIfNotFound_AndRollsBack()
        {
            _leadRepo.Setup(x => x.GetIdsByContactId(1, CancellationToken.None)).ReturnsAsync([10]);
            _contactRepo.Setup(x => x.SoftDelete(1, CancellationToken.None)).ReturnsAsync(0);

            Assert.ThrowsAsync<NotFoundException>(() =>
                _deleteHandler.Handle(new SoftDeleteContactCommand(1), CancellationToken.None)
            );
            _leadRepo.Verify(
                x => x.SoftDelete(It.IsAny<long>(), It.IsAny<CancellationToken>()),
                Times.Never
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
        public async Task RestoreContact_RestoresSoftDeletedContact()
        {
            _contactRepo
                .Setup(x => x.GetById(1, CancellationToken.None, true))
                .ReturnsAsync(
                    new Contact
                    {
                        Id = 1,
                        CompanyId = 2,
                        Name = "Deleted Contact",
                        Email = "deleted@test.com",
                    }
                );
            _companyRepo
                .Setup(x => x.GetById(2, CancellationToken.None, false))
                .ReturnsAsync(
                    new Company
                    {
                        Id = 2,
                        Name = "Active Company",
                        Industry = CompanyIndustry.Tech,
                    }
                );
            _contactRepo.Setup(x => x.Restore(1, CancellationToken.None)).ReturnsAsync(1);

            await _restoreHandler.Handle(new RestoreContactCommand(1), CancellationToken.None);

            _contactRepo.Verify(x => x.Restore(1, CancellationToken.None), Times.Once);
            _cache.Verify(
                x => x.RemoveByPrefixAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()),
                Times.Never
            );
        }

        [Test]
        public void RestoreContact_ThrowsIfCompanyIsSoftDeleted()
        {
            _contactRepo
                .Setup(x => x.GetById(1, CancellationToken.None, true))
                .ReturnsAsync(
                    new Contact
                    {
                        Id = 1,
                        CompanyId = 2,
                        Name = "Deleted Contact",
                        Email = "deleted@test.com",
                    }
                );
            _companyRepo
                .Setup(x => x.GetById(2, CancellationToken.None, false))
                .ReturnsAsync((Company?)null);

            Assert.ThrowsAsync<BusinessRuleException>(() =>
                _restoreHandler.Handle(new RestoreContactCommand(1), CancellationToken.None)
            );

            _contactRepo.Verify(x => x.Restore(1, CancellationToken.None), Times.Never);
        }

        [Test]
        public async Task HardDeleteContact_HardDeletesContactGraphInTransaction()
        {
            _contactRepo
                .Setup(x => x.GetById(1, CancellationToken.None, true))
                .ReturnsAsync(
                    new Contact
                    {
                        Id = 1,
                        CompanyId = 2,
                        Name = "Deleted Contact",
                        Email = "deleted@test.com",
                    }
                );
            _leadRepo
                .Setup(x => x.GetIdsByContactId(1, CancellationToken.None, true))
                .ReturnsAsync([10, 11]);
            _nclRepo.Setup(x => x.HardDeleteByContactId(1, CancellationToken.None)).ReturnsAsync(1);
            _orderItemRepo
                .Setup(x => x.HardDeleteByLeadId(10, CancellationToken.None))
                .ReturnsAsync(2);
            _orderItemRepo
                .Setup(x => x.HardDeleteByLeadId(11, CancellationToken.None))
                .ReturnsAsync(1);
            _orderRepo.Setup(x => x.HardDeleteByLeadId(10, CancellationToken.None)).ReturnsAsync(1);
            _orderRepo.Setup(x => x.HardDeleteByLeadId(11, CancellationToken.None)).ReturnsAsync(0);
            _followUpRepo
                .Setup(x => x.HardDeleteByLeadId(10, CancellationToken.None))
                .ReturnsAsync(2);
            _followUpRepo
                .Setup(x => x.HardDeleteByLeadId(11, CancellationToken.None))
                .ReturnsAsync(1);
            _leadRepo.Setup(x => x.HardDelete(10, CancellationToken.None)).ReturnsAsync(1);
            _leadRepo.Setup(x => x.HardDelete(11, CancellationToken.None)).ReturnsAsync(1);
            _contactRepo.Setup(x => x.HardDelete(1, CancellationToken.None)).ReturnsAsync(1);

            await _hardDeleteHandler.Handle(
                new HardDeleteContactCommand(1),
                CancellationToken.None
            );

            _unitOfWork.Verify(x => x.BeginTransactionAsync(CancellationToken.None), Times.Once);
            _contactRepo.Verify(x => x.GetById(1, CancellationToken.None, true), Times.Once);
            _leadRepo.Verify(x => x.GetIdsByContactId(1, CancellationToken.None, true), Times.Once);
            _contactRepo.Verify(x => x.HardDelete(1, CancellationToken.None), Times.Once);
            _unitOfWork.Verify(x => x.CommitAsync(CancellationToken.None), Times.Once);
            _unitOfWork.Verify(x => x.RollbackAsync(), Times.Never);
            _cache.Verify(
                x => x.RemoveByPrefixAsync(CacheKeys.NoCallList, CancellationToken.None),
                Times.Once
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
        public void HardDeleteContact_ThrowsIfSoftDeletedContactNotFound_AndRollsBack()
        {
            _contactRepo
                .Setup(x => x.GetById(1, CancellationToken.None, true))
                .ReturnsAsync((Contact?)null);

            Assert.ThrowsAsync<NotFoundException>(() =>
                _hardDeleteHandler.Handle(new HardDeleteContactCommand(1), CancellationToken.None)
            );

            _leadRepo.Verify(
                x => x.GetIdsByContactId(It.IsAny<long>(), It.IsAny<CancellationToken>(), true),
                Times.Never
            );
            _contactRepo.Verify(
                x => x.HardDelete(It.IsAny<long>(), It.IsAny<CancellationToken>()),
                Times.Never
            );
            _unitOfWork.Verify(x => x.RollbackAsync(), Times.Once);
        }
    }
}
