using Microsoft.Extensions.Logging;
using Moq;
using SalesPlatform.Application.Abstractions.Auth;
using SalesPlatform.Application.Abstractions.Caching;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.Common.Caching;
using SalesPlatform.Application.Common.Pagination;
using SalesPlatform.Application.Companies.Commands;
using SalesPlatform.Application.Companies.Handlers;
using SalesPlatform.Application.Companies.Queries;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Domain.Entities;
using SalesPlatform.Domain.Enums;

namespace SalesPlatform.Application.Tests.Companies
{
    [TestFixture]
    public class CompanyHandlersTests
    {
        private Mock<ICurrentUser> _currentUser = null!;

        private Mock<ICompanyRepository> _companyRepo = null!;
        private Mock<IContactRepository> _contactRepo = null!;
        private Mock<ILeadRepository> _leadRepo = null!;
        private Mock<IFollowUpRepository> _followUpRepo = null!;
        private Mock<IOrderRepository> _orderRepo = null!;
        private Mock<IOrderItemRepository> _orderItemRepo = null!;
        private Mock<INoCallListRepository> _nclRepo = null!;
        private Mock<IAnalyticsRepository> _analyticsRepo = null!;
        private Mock<ICache> _cache = null!;
        private Mock<IUnitOfWork> _unitOfWork = null!;
        private Mock<IRepository> _repo = null!;

        private CreateCompanyHandler _createHandler = null!;
        private UpdateCompanyHandler _updateHandler = null!;
        private SoftDeleteCompanyHandler _deleteHandler = null!;
        private RestoreCompanyHandler _restoreHandler = null!;
        private HardDeleteCompanyHandler _hardDeleteHandler = null!;
        private GetAllCompaniesHandler _getAllHandler = null!;
        private GetSoftDeletedCompaniesHandler _getSoftDeletedHandler = null!;
        private GetCompanyByIdHandler _getByIdHandler = null!;

        [SetUp]
        public void SetUp()
        {
            _currentUser = new Mock<ICurrentUser>();
            _currentUser.Setup(x => x.Role).Returns(EmployeeRole.Admin);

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
            _contactRepo = new Mock<IContactRepository>();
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

            _repo = new Mock<IRepository>();
            _repo.SetupGet(x => x.Companies).Returns(_companyRepo.Object);
            _repo.SetupGet(x => x.Contacts).Returns(_contactRepo.Object);
            _repo.SetupGet(x => x.Leads).Returns(_leadRepo.Object);
            _repo.SetupGet(x => x.FollowUps).Returns(_followUpRepo.Object);
            _repo.SetupGet(x => x.Orders).Returns(_orderRepo.Object);
            _repo.SetupGet(x => x.OrderItems).Returns(_orderItemRepo.Object);
            _repo.SetupGet(x => x.NoCallList).Returns(_nclRepo.Object);
            _repo.SetupGet(x => x.Analytics).Returns(_analyticsRepo.Object);

            _createHandler = new CreateCompanyHandler(
                new Mock<ILogger<CreateCompanyHandler>>().Object,
                _currentUser.Object,
                _repo.Object
            );
            _updateHandler = new UpdateCompanyHandler(
                new Mock<ILogger<UpdateCompanyHandler>>().Object,
                _currentUser.Object,
                _repo.Object
            );
            _deleteHandler = new SoftDeleteCompanyHandler(
                new Mock<ILogger<SoftDeleteCompanyHandler>>().Object,
                _currentUser.Object,
                _cache.Object,
                _unitOfWork.Object,
                _repo.Object
            );
            _restoreHandler = new RestoreCompanyHandler(
                new Mock<ILogger<RestoreCompanyHandler>>().Object,
                _currentUser.Object,
                _repo.Object
            );
            _hardDeleteHandler = new HardDeleteCompanyHandler(
                new Mock<ILogger<HardDeleteCompanyHandler>>().Object,
                _currentUser.Object,
                _cache.Object,
                _unitOfWork.Object,
                _repo.Object
            );
            _getAllHandler = new GetAllCompaniesHandler(
                new Mock<ILogger<GetAllCompaniesHandler>>().Object,
                _currentUser.Object,
                _repo.Object
            );
            _getSoftDeletedHandler = new GetSoftDeletedCompaniesHandler(
                new Mock<ILogger<GetSoftDeletedCompaniesHandler>>().Object,
                _currentUser.Object,
                _repo.Object
            );
            _getByIdHandler = new GetCompanyByIdHandler(
                new Mock<ILogger<GetCompanyByIdHandler>>().Object,
                _currentUser.Object,
                _repo.Object
            );
        }

        [Test]
        public async Task CreateCompany_ReturnsId()
        {
            _companyRepo
                .Setup(x => x.Create(It.IsAny<Company>(), CancellationToken.None))
                .ReturnsAsync(42L);

            var command = new CreateCompanyCommand("TestCo", CompanyIndustry.Tech);
            var result = await _createHandler.Handle(command, CancellationToken.None);

            _companyRepo.Verify(
                x =>
                    x.Create(
                        It.Is<Company>(c =>
                            c.Name == "TestCo" && c.Industry == CompanyIndustry.Tech
                        ),
                        CancellationToken.None
                    ),
                Times.Once
            );
            Assert.That(result, Is.EqualTo(42L));
        }

        [Test]
        public async Task CreateCompany_WithOtherIndustry_PersistsCustomIndustryName()
        {
            _companyRepo
                .Setup(x => x.Create(It.IsAny<Company>(), CancellationToken.None))
                .ReturnsAsync(43L);

            var command = new CreateCompanyCommand(
                "TestCo",
                CompanyIndustry.Other,
                "  Biotechnology  "
            );

            var result = await _createHandler.Handle(command, CancellationToken.None);

            _companyRepo.Verify(
                x =>
                    x.GetByNameAndIndustry(
                        "TestCo",
                        CompanyIndustry.Other,
                        "Biotechnology",
                        CancellationToken.None
                    ),
                Times.Once
            );
            _companyRepo.Verify(
                x =>
                    x.Create(
                        It.Is<Company>(c =>
                            c.Name == "TestCo"
                            && c.Industry == CompanyIndustry.Other
                            && c.CustomIndustryName == "Biotechnology"
                        ),
                        CancellationToken.None
                    ),
                Times.Once
            );
            Assert.That(result, Is.EqualTo(43L));
        }

        [Test]
        public void CreateCompany_WithSoftDeletedSameNameAndIndustry_ThrowsBeforeCreating()
        {
            _companyRepo
                .Setup(x =>
                    x.GetByNameAndIndustry(
                        "DeletedCo",
                        CompanyIndustry.Other,
                        "Utilities",
                        CancellationToken.None
                    )
                )
                .ReturnsAsync((Company?)null);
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

            var command = new CreateCompanyCommand(
                "DeletedCo",
                CompanyIndustry.Other,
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
        }

        [Test]
        public void CreateCompany_WithOtherIndustryMissingCustomIndustry_Throws()
        {
            var command = new CreateCompanyCommand("TestCo", CompanyIndustry.Other);

            Assert.ThrowsAsync<BusinessRuleException>(() =>
                _createHandler.Handle(command, CancellationToken.None)
            );
            _companyRepo.Verify(
                x => x.Create(It.IsAny<Company>(), It.IsAny<CancellationToken>()),
                Times.Never
            );
        }

        [Test]
        public async Task GetAllCompanies_ReturnsList()
        {
            var list = new List<Company>
            {
                new Company()
                {
                    Id = 1,
                    Name = "Co1",
                    Industry = CompanyIndustry.Tech,
                    CreatedAt = DateTime.Now,
                },
                new Company()
                {
                    Id = 2,
                    Name = "Co2",
                    Industry = CompanyIndustry.Finance,
                    CreatedAt = DateTime.Now,
                },
            };
            _companyRepo
                .Setup(x => x.GetAll(1, 50, null, CancellationToken.None))
                .ReturnsAsync(new PagedResult<Company>(list, 1, 50, list.Count));

            var result = await _getAllHandler.Handle(
                new GetAllCompaniesQuery(1, 50),
                CancellationToken.None
            );

            Assert.Multiple(() =>
            {
                Assert.That(result.Items, Has.Count.EqualTo(2));
                Assert.That(result.TotalCount, Is.EqualTo(2));
                Assert.That(result.Items.Any(c => c.Name == "Co1"));
            });
        }

        [Test]
        public async Task GetAllCompanies_PassesSearchToRepository()
        {
            _companyRepo
                .Setup(x => x.GetAll(1, 50, "Acme", CancellationToken.None))
                .ReturnsAsync(new PagedResult<Company>([], 1, 50, 0));

            await _getAllHandler.Handle(
                new GetAllCompaniesQuery(1, 50, "Acme"),
                CancellationToken.None
            );

            _companyRepo.Verify(x => x.GetAll(1, 50, "Acme", CancellationToken.None), Times.Once);
        }

        [Test]
        public async Task GetSoftDeletedCompanies_PassesSearchToRepository()
        {
            _companyRepo
                .Setup(x => x.GetAll(1, 10, "Deleted", CancellationToken.None, true))
                .ReturnsAsync(new PagedResult<Company>([], 1, 10, 0));

            await _getSoftDeletedHandler.Handle(
                new GetSoftDeletedCompaniesQuery(1, 10, "Deleted"),
                CancellationToken.None
            );

            _companyRepo.Verify(
                x => x.GetAll(1, 10, "Deleted", CancellationToken.None, true),
                Times.Once
            );
        }

        [Test]
        public async Task GetCompanyById_ReturnsCompany()
        {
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

            var result = await _getByIdHandler.Handle(
                new GetCompanyByIdQuery(1),
                CancellationToken.None
            );

            Assert.Multiple(() =>
            {
                Assert.That(result, Is.Not.Null);
                Assert.That(result.Name, Is.EqualTo("Co1"));
            });
        }

        [Test]
        public void UpdateCompany_ThrowsIfNotFound()
        {
            _companyRepo
                .Setup(x => x.GetById(1, CancellationToken.None))
                .ReturnsAsync((Company?)null);

            var command = new UpdateCompanyCommand(1, "NewName", CompanyIndustry.Tech);

            Assert.ThrowsAsync<NotFoundException>(() =>
                _updateHandler.Handle(command, CancellationToken.None)
            );
        }

        [Test]
        public async Task UpdateCompany_WithOtherIndustry_PersistsCustomIndustryName()
        {
            _companyRepo
                .Setup(x => x.GetById(1, CancellationToken.None))
                .ReturnsAsync(
                    new Company
                    {
                        Id = 1,
                        Name = "OldCo",
                        Industry = CompanyIndustry.Tech,
                        CreatedAt = DateTime.UtcNow,
                    }
                );
            _companyRepo
                .Setup(x => x.Update(It.IsAny<Company>(), CancellationToken.None))
                .ReturnsAsync(1);

            var command = new UpdateCompanyCommand(
                1,
                "NewCo",
                CompanyIndustry.Other,
                "  Life Sciences  "
            );

            await _updateHandler.Handle(command, CancellationToken.None);

            _companyRepo.Verify(
                x =>
                    x.GetByNameAndIndustry(
                        "NewCo",
                        CompanyIndustry.Other,
                        "Life Sciences",
                        CancellationToken.None
                    ),
                Times.Once
            );
            _companyRepo.Verify(
                x =>
                    x.Update(
                        It.Is<Company>(c =>
                            c.Id == 1
                            && c.Name == "NewCo"
                            && c.Industry == CompanyIndustry.Other
                            && c.CustomIndustryName == "Life Sciences"
                        ),
                        CancellationToken.None
                    ),
                Times.Once
            );
        }

        [Test]
        public async Task SoftDeleteCompany_SoftDeletesCompanyAndRelatedContactGraphsInTransaction()
        {
            _contactRepo
                .Setup(x => x.GetIdsByCompanyId(1, CancellationToken.None))
                .ReturnsAsync([5, 6]);
            _companyRepo.Setup(x => x.SoftDelete(1, CancellationToken.None)).ReturnsAsync(1);
            _nclRepo.Setup(x => x.HardDeleteByCompanyId(1, CancellationToken.None)).ReturnsAsync(1);
            _nclRepo.Setup(x => x.HardDeleteByContactId(5, CancellationToken.None)).ReturnsAsync(1);
            _leadRepo.Setup(x => x.GetIdsByContactId(5, CancellationToken.None)).ReturnsAsync([10]);
            _leadRepo
                .Setup(x => x.GetIdsByContactId(6, CancellationToken.None))
                .ReturnsAsync([11, 12]);
            _contactRepo.Setup(x => x.SoftDelete(5, CancellationToken.None)).ReturnsAsync(1);
            _contactRepo.Setup(x => x.SoftDelete(6, CancellationToken.None)).ReturnsAsync(1);
            _leadRepo.Setup(x => x.SoftDelete(10, CancellationToken.None)).ReturnsAsync(1);
            _leadRepo.Setup(x => x.SoftDelete(11, CancellationToken.None)).ReturnsAsync(1);
            _leadRepo.Setup(x => x.SoftDelete(12, CancellationToken.None)).ReturnsAsync(1);
            _followUpRepo
                .Setup(x => x.SoftDeleteByLeadId(10, CancellationToken.None))
                .ReturnsAsync(2);
            _followUpRepo
                .Setup(x => x.SoftDeleteByLeadId(11, CancellationToken.None))
                .ReturnsAsync(1);
            _followUpRepo
                .Setup(x => x.SoftDeleteByLeadId(12, CancellationToken.None))
                .ReturnsAsync(0);
            _orderRepo.Setup(x => x.SoftDeleteByLeadId(10, CancellationToken.None)).ReturnsAsync(1);
            _orderRepo.Setup(x => x.SoftDeleteByLeadId(11, CancellationToken.None)).ReturnsAsync(1);
            _orderRepo.Setup(x => x.SoftDeleteByLeadId(12, CancellationToken.None)).ReturnsAsync(0);

            await _deleteHandler.Handle(new SoftDeleteCompanyCommand(1), CancellationToken.None);

            _unitOfWork.Verify(x => x.BeginTransactionAsync(CancellationToken.None), Times.Once);
            _companyRepo.Verify(x => x.SoftDelete(1, CancellationToken.None), Times.Once);
            _contactRepo.Verify(x => x.SoftDelete(5, CancellationToken.None), Times.Once);
            _contactRepo.Verify(x => x.SoftDelete(6, CancellationToken.None), Times.Once);
            _leadRepo.Verify(x => x.SoftDelete(10, CancellationToken.None), Times.Once);
            _leadRepo.Verify(x => x.SoftDelete(11, CancellationToken.None), Times.Once);
            _leadRepo.Verify(x => x.SoftDelete(12, CancellationToken.None), Times.Once);
            _nclRepo.Verify(x => x.HardDeleteByCompanyId(1, CancellationToken.None), Times.Once);
            _nclRepo.Verify(x => x.HardDeleteByContactId(5, CancellationToken.None), Times.Once);
            _nclRepo.Verify(x => x.HardDeleteByContactId(6, CancellationToken.None), Times.Once);
            _unitOfWork.Verify(x => x.CommitAsync(CancellationToken.None), Times.Once);
            _cache.Verify(
                x => x.RemoveByPrefixAsync(CacheKeys.NoCallList, CancellationToken.None),
                Times.Once
            );
            _unitOfWork.Verify(x => x.RollbackAsync(), Times.Never);
        }

        [Test]
        public void SoftDeleteCompany_ThrowsIfNotFound_AndRollsBack()
        {
            _contactRepo
                .Setup(x => x.GetIdsByCompanyId(1, CancellationToken.None))
                .ReturnsAsync([5]);
            _companyRepo.Setup(x => x.SoftDelete(1, CancellationToken.None)).ReturnsAsync(0);

            Assert.ThrowsAsync<NotFoundException>(() =>
                _deleteHandler.Handle(new SoftDeleteCompanyCommand(1), CancellationToken.None)
            );
            _contactRepo.Verify(
                x => x.SoftDelete(It.IsAny<long>(), It.IsAny<CancellationToken>()),
                Times.Never
            );
            _leadRepo.Verify(
                x => x.SoftDelete(It.IsAny<long>(), It.IsAny<CancellationToken>()),
                Times.Never
            );
            _unitOfWork.Verify(x => x.RollbackAsync(), Times.Once);
        }

        [Test]
        public async Task RestoreCompany_RestoresSoftDeletedCompany()
        {
            _companyRepo.Setup(x => x.Restore(1, CancellationToken.None)).ReturnsAsync(1);

            await _restoreHandler.Handle(new RestoreCompanyCommand(1), CancellationToken.None);

            _companyRepo.Verify(x => x.Restore(1, CancellationToken.None), Times.Once);
            _cache.Verify(
                x => x.RemoveByPrefixAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()),
                Times.Never
            );
        }

        [Test]
        public void RestoreCompany_ThrowsIfDeletedCompanyNotFound()
        {
            _companyRepo.Setup(x => x.Restore(1, CancellationToken.None)).ReturnsAsync(0);

            Assert.ThrowsAsync<NotFoundException>(() =>
                _restoreHandler.Handle(new RestoreCompanyCommand(1), CancellationToken.None)
            );
        }

        [Test]
        public async Task HardDeleteCompany_HardDeletesCompanyGraphInTransaction()
        {
            _companyRepo
                .Setup(x => x.GetById(1, CancellationToken.None, true))
                .ReturnsAsync(
                    new Company
                    {
                        Id = 1,
                        Name = "Deleted Co",
                        Industry = CompanyIndustry.Tech,
                        CreatedAt = DateTime.UtcNow,
                    }
                );
            _contactRepo
                .Setup(x => x.GetIdsByCompanyId(1, CancellationToken.None, true))
                .ReturnsAsync([5, 6]);
            _nclRepo.Setup(x => x.HardDeleteByCompanyId(1, CancellationToken.None)).ReturnsAsync(1);
            _nclRepo.Setup(x => x.HardDeleteByContactId(5, CancellationToken.None)).ReturnsAsync(1);
            _nclRepo.Setup(x => x.HardDeleteByContactId(6, CancellationToken.None)).ReturnsAsync(0);
            _leadRepo
                .Setup(x => x.GetIdsByContactId(5, CancellationToken.None, true))
                .ReturnsAsync([10]);
            _leadRepo
                .Setup(x => x.GetIdsByContactId(6, CancellationToken.None, true))
                .ReturnsAsync([11, 12]);
            _orderItemRepo
                .Setup(x => x.HardDeleteByLeadId(10, CancellationToken.None))
                .ReturnsAsync(2);
            _orderItemRepo
                .Setup(x => x.HardDeleteByLeadId(11, CancellationToken.None))
                .ReturnsAsync(1);
            _orderItemRepo
                .Setup(x => x.HardDeleteByLeadId(12, CancellationToken.None))
                .ReturnsAsync(0);
            _orderRepo.Setup(x => x.HardDeleteByLeadId(10, CancellationToken.None)).ReturnsAsync(1);
            _orderRepo.Setup(x => x.HardDeleteByLeadId(11, CancellationToken.None)).ReturnsAsync(1);
            _orderRepo.Setup(x => x.HardDeleteByLeadId(12, CancellationToken.None)).ReturnsAsync(0);
            _followUpRepo
                .Setup(x => x.HardDeleteByLeadId(10, CancellationToken.None))
                .ReturnsAsync(2);
            _followUpRepo
                .Setup(x => x.HardDeleteByLeadId(11, CancellationToken.None))
                .ReturnsAsync(1);
            _followUpRepo
                .Setup(x => x.HardDeleteByLeadId(12, CancellationToken.None))
                .ReturnsAsync(0);
            _leadRepo.Setup(x => x.HardDelete(10, CancellationToken.None)).ReturnsAsync(1);
            _leadRepo.Setup(x => x.HardDelete(11, CancellationToken.None)).ReturnsAsync(1);
            _leadRepo.Setup(x => x.HardDelete(12, CancellationToken.None)).ReturnsAsync(1);
            _contactRepo.Setup(x => x.HardDelete(5, CancellationToken.None)).ReturnsAsync(1);
            _contactRepo.Setup(x => x.HardDelete(6, CancellationToken.None)).ReturnsAsync(1);
            _companyRepo.Setup(x => x.HardDelete(1, CancellationToken.None)).ReturnsAsync(1);

            await _hardDeleteHandler.Handle(
                new HardDeleteCompanyCommand(1),
                CancellationToken.None
            );

            _unitOfWork.Verify(x => x.BeginTransactionAsync(CancellationToken.None), Times.Once);
            _companyRepo.Verify(x => x.GetById(1, CancellationToken.None, true), Times.Once);
            _contactRepo.Verify(
                x => x.GetIdsByCompanyId(1, CancellationToken.None, true),
                Times.Once
            );
            _nclRepo.Verify(x => x.HardDeleteByCompanyId(1, CancellationToken.None), Times.Once);
            _nclRepo.Verify(x => x.HardDeleteByContactId(5, CancellationToken.None), Times.Once);
            _nclRepo.Verify(x => x.HardDeleteByContactId(6, CancellationToken.None), Times.Once);
            _companyRepo.Verify(x => x.HardDelete(1, CancellationToken.None), Times.Once);
            _unitOfWork.Verify(x => x.CommitAsync(CancellationToken.None), Times.Once);
            _unitOfWork.Verify(x => x.RollbackAsync(), Times.Never);
            _cache.Verify(
                x => x.RemoveByPrefixAsync(CacheKeys.NoCallList, CancellationToken.None),
                Times.Once
            );
            _cache.Verify(
                x =>
                    x.RemoveByPrefixAsync(
                        CacheKeys.Analytics.RevenueBySalesRepPrefix(),
                        CancellationToken.None
                    ),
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
        public void HardDeleteCompany_ThrowsIfDeletedCompanyNotFound_AndRollsBack()
        {
            _companyRepo
                .Setup(x => x.GetById(1, CancellationToken.None, true))
                .ReturnsAsync((Company?)null);

            Assert.ThrowsAsync<NotFoundException>(() =>
                _hardDeleteHandler.Handle(new HardDeleteCompanyCommand(1), CancellationToken.None)
            );

            _contactRepo.Verify(
                x =>
                    x.GetIdsByCompanyId(
                        It.IsAny<long>(),
                        It.IsAny<CancellationToken>(),
                        It.IsAny<bool>()
                    ),
                Times.Never
            );
            _companyRepo.Verify(
                x => x.HardDelete(It.IsAny<long>(), It.IsAny<CancellationToken>()),
                Times.Never
            );
            _unitOfWork.Verify(x => x.RollbackAsync(), Times.Once);
        }
    }
}
