using Microsoft.Extensions.Logging;
using Moq;
using SalesPlatform.Application.Abstractions.Auth;
using SalesPlatform.Application.Abstractions.Repositories;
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
        private Mock<IRepository> _repo = null!;

        private CreateCompanyHandler _createHandler = null!;
        private UpdateCompanyHandler _updateHandler = null!;
        private DeleteCompanyHandler _deleteHandler = null!;
        private GetAllCompaniesHandler _getAllHandler = null!;
        private GetCompanyByIdHandler _getByIdHandler = null!;

        [SetUp]
        public void SetUp()
        {
            _currentUser = new Mock<ICurrentUser>();
            _currentUser.Setup(x => x.Role).Returns(EmployeeRole.Admin);

            _companyRepo = new Mock<ICompanyRepository>();

            _repo = new Mock<IRepository>();
            _repo.SetupGet(x => x.Companies).Returns(_companyRepo.Object);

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
            _deleteHandler = new DeleteCompanyHandler(
                new Mock<ILogger<DeleteCompanyHandler>>().Object,
                _currentUser.Object,
                _repo.Object
            );
            _getAllHandler = new GetAllCompaniesHandler(
                new Mock<ILogger<GetAllCompaniesHandler>>().Object,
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
                .Setup(x => x.GetAll(1, 50, CancellationToken.None))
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

            var command = new UpdateCompanyCommand(1, "NewName", CompanyIndustry.Other);

            Assert.ThrowsAsync<NotFoundException>(() =>
                _updateHandler.Handle(command, CancellationToken.None)
            );
        }

        [Test]
        public void DeleteCompany_ThrowsIfNotFound()
        {
            _companyRepo
                .Setup(x => x.GetById(1, CancellationToken.None))
                .ReturnsAsync((Company?)null);

            var command = new DeleteCompanyCommand(1);

            Assert.ThrowsAsync<NotFoundException>(() =>
                _deleteHandler.Handle(command, CancellationToken.None)
            );
        }
    }
}
