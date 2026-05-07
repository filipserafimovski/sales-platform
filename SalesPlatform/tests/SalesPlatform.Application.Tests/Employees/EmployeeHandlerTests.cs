using Microsoft.Extensions.Logging;
using Moq;
using SalesPlatform.Application.Abstractions.Auth;
using SalesPlatform.Application.Abstractions.Caching;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.Common.Caching;
using SalesPlatform.Application.Common.Pagination;
using SalesPlatform.Application.Employees.Commands;
using SalesPlatform.Application.Employees.DTOs;
using SalesPlatform.Application.Employees.Handlers;
using SalesPlatform.Application.Employees.Queries;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Domain.Entities;
using SalesPlatform.Domain.Enums;

namespace SalesPlatform.Application.Tests.Employees
{
    [TestFixture]
    public class EmployeeHandlersTests
    {
        private Mock<ICurrentUser> _currentUser = null!;

        private Mock<ICache> _cache = null!;

        private Mock<IRepository> _repo = null!;
        private Mock<IAnalyticsRepository> _analyticsRepo = null!;
        private Mock<IEmployeeRepository> _employeeRepo = null!;
        private Mock<IProductRepository> _productRepo = null!;
        private Mock<IUnitOfWork> _unitOfWork = null!;

        private CreateEmployeeHandler _createHandler = null!;
        private UpdateEmployeeHandler _updateHandler = null!;
        private DeactivateEmployeeHandler _deactivateHandler = null!;
        private ReactivateEmployeeHandler _reactivateHandler = null!;
        private HardDeleteEmployeeHandler _hardDeleteHandler = null!;
        private GetEmployeeByIdHandler _getByIdHandler = null!;
        private GetAllEmployeesHandler _getAllHandler = null!;
        private GetInactiveEmployeesHandler _getInactiveHandler = null!;
        private GetCurrentEmployeeHandler _getCurrentEmployeeHandler = null!;
        private GetCurrentTeamHandler _getCurrentTeamHandler = null!;
        private AssignManagerHandler _assignManagerHandler = null!;
        private AssignProductHandler _assignProductHandler = null!;

        [SetUp]
        public void SetUp()
        {
            _currentUser = new Mock<ICurrentUser>();
            _currentUser.Setup(x => x.Role).Returns(EmployeeRole.Admin);

            _cache = new Mock<ICache>();

            _repo = new Mock<IRepository>();
            _analyticsRepo = new Mock<IAnalyticsRepository>();
            _employeeRepo = new Mock<IEmployeeRepository>();
            _productRepo = new Mock<IProductRepository>();
            _unitOfWork = new Mock<IUnitOfWork>();
            _unitOfWork
                .Setup(x => x.BeginTransactionAsync(CancellationToken.None))
                .Returns(Task.CompletedTask);
            _unitOfWork
                .Setup(x => x.CommitAsync(CancellationToken.None))
                .Returns(Task.CompletedTask);
            _unitOfWork.Setup(x => x.RollbackAsync()).Returns(Task.CompletedTask);

            _repo.SetupGet(x => x.Employees).Returns(_employeeRepo.Object);
            _repo.SetupGet(x => x.Analytics).Returns(_analyticsRepo.Object);
            _repo.SetupGet(x => x.Products).Returns(_productRepo.Object);

            _createHandler = new CreateEmployeeHandler(
                new Mock<ILogger<CreateEmployeeHandler>>().Object,
                _currentUser.Object,
                _repo.Object,
                _cache.Object
            );
            _updateHandler = new UpdateEmployeeHandler(
                new Mock<ILogger<UpdateEmployeeHandler>>().Object,
                _currentUser.Object,
                _repo.Object,
                _cache.Object
            );
            _deactivateHandler = new DeactivateEmployeeHandler(
                new Mock<ILogger<DeactivateEmployeeHandler>>().Object,
                _currentUser.Object,
                _repo.Object,
                _cache.Object
            );
            _reactivateHandler = new ReactivateEmployeeHandler(
                new Mock<ILogger<ReactivateEmployeeHandler>>().Object,
                _currentUser.Object,
                _repo.Object,
                _cache.Object
            );
            _hardDeleteHandler = new HardDeleteEmployeeHandler(
                new Mock<ILogger<HardDeleteEmployeeHandler>>().Object,
                _currentUser.Object,
                _unitOfWork.Object,
                _repo.Object,
                _cache.Object
            );
            _getByIdHandler = new GetEmployeeByIdHandler(
                new Mock<ILogger<GetEmployeeByIdHandler>>().Object,
                _currentUser.Object,
                _repo.Object
            );
            _getAllHandler = new GetAllEmployeesHandler(
                new Mock<ILogger<GetAllEmployeesHandler>>().Object,
                _currentUser.Object,
                _repo.Object,
                _cache.Object
            );
            _getInactiveHandler = new GetInactiveEmployeesHandler(
                _currentUser.Object,
                _repo.Object
            );
            _getCurrentEmployeeHandler = new GetCurrentEmployeeHandler(
                new Mock<ILogger<GetCurrentEmployeeHandler>>().Object,
                _currentUser.Object,
                _repo.Object
            );
            _getCurrentTeamHandler = new GetCurrentTeamHandler(
                new Mock<ILogger<GetCurrentTeamHandler>>().Object,
                _currentUser.Object,
                _repo.Object
            );
            _assignManagerHandler = new AssignManagerHandler(
                new Mock<ILogger<AssignManagerHandler>>().Object,
                _currentUser.Object,
                _repo.Object,
                _cache.Object
            );
            _assignProductHandler = new AssignProductHandler(
                new Mock<ILogger<AssignProductHandler>>().Object,
                _currentUser.Object,
                _repo.Object,
                _cache.Object
            );
        }

        [Test]
        public async Task CreateEmployee_ReturnsId()
        {
            _employeeRepo
                .Setup(x => x.Create(It.IsAny<Employee>(), CancellationToken.None))
                .ReturnsAsync(101L);

            var command = new CreateEmployeeCommand(
                "Alice",
                "alice@test.com",
                "Alice123!",
                EmployeeRole.SalesRep
            );
            var result = await _createHandler.Handle(command, CancellationToken.None);

            _employeeRepo.Verify(
                x =>
                    x.Create(
                        It.Is<Employee>(e =>
                            e.Name == "Alice"
                            && e.Email == "alice@test.com"
                            && e.Role == EmployeeRole.SalesRep
                        ),
                        CancellationToken.None
                    ),
                Times.Once
            );
            Assert.That(result, Is.EqualTo(101L));
        }

        [Test]
        public void UpdateEmployee_ThrowsIfNotFound()
        {
            _employeeRepo
                .Setup(x => x.GetById(1, CancellationToken.None))
                .ReturnsAsync((Employee?)null);

            var command = new UpdateEmployeeCommand(
                1,
                "NewName",
                "email@test.com",
                EmployeeRole.SalesRep
            );

            Assert.ThrowsAsync<NotFoundException>(() =>
                _updateHandler.Handle(command, CancellationToken.None)
            );
        }

        [Test]
        public void DeleteEmployee_ThrowsIfNotFound()
        {
            _employeeRepo
                .Setup(x => x.GetById(1, CancellationToken.None))
                .ReturnsAsync((Employee?)null);

            var command = new DeactivateEmployeeCommand(1);

            Assert.ThrowsAsync<NotFoundException>(() =>
                _deactivateHandler.Handle(command, CancellationToken.None)
            );
        }

        [Test]
        public void DeleteEmployee_WhenManagerHasActiveReports_ThrowsBusinessRuleException()
        {
            _employeeRepo
                .Setup(x => x.GetById(10, CancellationToken.None))
                .ReturnsAsync(
                    new Employee
                    {
                        Id = 10,
                        Name = "Manager",
                        Role = EmployeeRole.SalesManager,
                    }
                );
            _employeeRepo
                .Setup(x => x.CountAssignedEmployees(10, CancellationToken.None))
                .ReturnsAsync(1);

            Assert.ThrowsAsync<BusinessRuleException>(() =>
                _deactivateHandler.Handle(new DeactivateEmployeeCommand(10), CancellationToken.None)
            );
            _employeeRepo.Verify(
                x => x.Deactivate(It.IsAny<long>(), It.IsAny<CancellationToken>()),
                Times.Never
            );
        }

        [Test]
        public async Task DeleteEmployee_WhenManagerHasNoActiveReports_Deactivates()
        {
            _employeeRepo
                .Setup(x => x.GetById(10, CancellationToken.None))
                .ReturnsAsync(
                    new Employee
                    {
                        Id = 10,
                        Name = "Manager",
                        Role = EmployeeRole.SalesManager,
                    }
                );
            _employeeRepo
                .Setup(x => x.CountAssignedEmployees(10, CancellationToken.None))
                .ReturnsAsync(0);
            _employeeRepo.Setup(x => x.Deactivate(10, CancellationToken.None)).ReturnsAsync(1);

            await _deactivateHandler.Handle(
                new DeactivateEmployeeCommand(10),
                CancellationToken.None
            );

            _employeeRepo.Verify(x => x.Deactivate(10, CancellationToken.None), Times.Once);
        }

        [Test]
        public async Task ReactivateEmployee_ReactivatesInactiveEmployeeAndInvalidatesCaches()
        {
            _employeeRepo
                .Setup(x => x.GetInactiveById(10, CancellationToken.None))
                .ReturnsAsync(
                    new Employee
                    {
                        Id = 10,
                        Name = "Inactive Rep",
                        Role = EmployeeRole.SalesRep,
                        ManagerId = 5,
                    }
                );
            _employeeRepo.Setup(x => x.Reactivate(10, CancellationToken.None)).ReturnsAsync(1);

            await _reactivateHandler.Handle(
                new ReactivateEmployeeCommand(10),
                CancellationToken.None
            );

            _employeeRepo.Verify(x => x.Reactivate(10, CancellationToken.None), Times.Once);
            _cache.Verify(
                x => x.RemoveByPrefixAsync(CacheKeys.Employees.GetAll(), CancellationToken.None),
                Times.Once
            );
            _cache.Verify(
                x =>
                    x.RemoveByPrefixAsync(
                        CacheKeys.Employees.GetAllManagedBy(5),
                        CancellationToken.None
                    ),
                Times.Once
            );
        }

        [Test]
        public void ReactivateEmployee_ThrowsIfInactiveEmployeeNotFound()
        {
            _employeeRepo
                .Setup(x => x.GetInactiveById(10, CancellationToken.None))
                .ReturnsAsync((Employee?)null);

            Assert.ThrowsAsync<NotFoundException>(() =>
                _reactivateHandler.Handle(new ReactivateEmployeeCommand(10), CancellationToken.None)
            );

            _employeeRepo.Verify(
                x => x.Reactivate(It.IsAny<long>(), It.IsAny<CancellationToken>()),
                Times.Never
            );
        }

        [Test]
        public void HardDeleteEmployee_ThrowsWhenDeletingSelf()
        {
            _currentUser.Setup(x => x.EmployeeId).Returns(10);

            Assert.ThrowsAsync<BusinessRuleException>(() =>
                _hardDeleteHandler.Handle(new HardDeleteEmployeeCommand(10), CancellationToken.None)
            );

            _unitOfWork.Verify(
                x => x.BeginTransactionAsync(It.IsAny<CancellationToken>()),
                Times.Never
            );
        }

        [Test]
        public void HardDeleteEmployee_ThrowsIfInactiveEmployeeNotFound()
        {
            _currentUser.Setup(x => x.EmployeeId).Returns(99);
            _employeeRepo
                .Setup(x => x.GetInactiveById(10, CancellationToken.None))
                .ReturnsAsync((Employee?)null);

            Assert.ThrowsAsync<NotFoundException>(() =>
                _hardDeleteHandler.Handle(new HardDeleteEmployeeCommand(10), CancellationToken.None)
            );

            _unitOfWork.Verify(x => x.RollbackAsync(), Times.Once);
            _employeeRepo.Verify(
                x =>
                    x.HardDeleteOperationalReferences(
                        It.IsAny<long>(),
                        It.IsAny<CancellationToken>()
                    ),
                Times.Never
            );
        }

        [Test]
        public void HardDeleteEmployee_ThrowsIfEmployeesStillReportToTarget()
        {
            _currentUser.Setup(x => x.EmployeeId).Returns(99);
            _employeeRepo
                .Setup(x => x.GetInactiveById(10, CancellationToken.None))
                .ReturnsAsync(
                    new Employee
                    {
                        Id = 10,
                        Name = "Inactive Manager",
                        Role = EmployeeRole.SalesManager,
                    }
                );
            _employeeRepo
                .Setup(x => x.CountAssignedEmployees(10, CancellationToken.None))
                .ReturnsAsync(1);

            Assert.ThrowsAsync<BusinessRuleException>(() =>
                _hardDeleteHandler.Handle(new HardDeleteEmployeeCommand(10), CancellationToken.None)
            );

            _unitOfWork.Verify(x => x.RollbackAsync(), Times.Once);
            _employeeRepo.Verify(
                x =>
                    x.HardDeleteOperationalReferences(
                        It.IsAny<long>(),
                        It.IsAny<CancellationToken>()
                    ),
                Times.Never
            );
        }

        [Test]
        public async Task HardDeleteEmployee_CleansOperationalReferencesAndInvalidatesCaches()
        {
            _currentUser.Setup(x => x.EmployeeId).Returns(99);
            _employeeRepo
                .Setup(x => x.GetInactiveById(10, CancellationToken.None))
                .ReturnsAsync(
                    new Employee
                    {
                        Id = 10,
                        Name = "Inactive Rep",
                        Role = EmployeeRole.SalesRep,
                        ManagerId = 5,
                    }
                );
            _employeeRepo
                .Setup(x => x.CountAssignedEmployees(10, CancellationToken.None))
                .ReturnsAsync(0);
            _employeeRepo
                .Setup(x => x.HardDeleteOperationalReferences(10, CancellationToken.None))
                .ReturnsAsync(new EmployeeHardDeleteResult(1, 2, 3, 4, 5, 6, 7, 8, 9));
            _employeeRepo.Setup(x => x.HardDelete(10, CancellationToken.None)).ReturnsAsync(1);
            _analyticsRepo
                .Setup(x =>
                    x.RebuildQuarterlyLeaderboard(
                        It.IsAny<DateTime>(),
                        It.IsAny<DateTime>(),
                        CancellationToken.None
                    )
                )
                .Returns(Task.CompletedTask);

            await _hardDeleteHandler.Handle(
                new HardDeleteEmployeeCommand(10),
                CancellationToken.None
            );

            _unitOfWork.Verify(x => x.BeginTransactionAsync(CancellationToken.None), Times.Once);
            _employeeRepo.Verify(
                x => x.HardDeleteOperationalReferences(10, CancellationToken.None),
                Times.Once
            );
            _employeeRepo.Verify(x => x.HardDelete(10, CancellationToken.None), Times.Once);
            _unitOfWork.Verify(x => x.CommitAsync(CancellationToken.None), Times.Once);
            _unitOfWork.Verify(x => x.RollbackAsync(), Times.Never);
            _cache.Verify(
                x => x.RemoveByPrefixAsync(CacheKeys.Employees.GetAll(), CancellationToken.None),
                Times.Once
            );
            _cache.Verify(
                x =>
                    x.RemoveByPrefixAsync(
                        CacheKeys.Employees.GetAllManagedBy(5),
                        CancellationToken.None
                    ),
                Times.Once
            );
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
        public async Task GetEmployeeById_ReturnsEmployee()
        {
            _employeeRepo
                .Setup(x => x.GetById(1, CancellationToken.None))
                .ReturnsAsync(new Employee() { Id = 1 });

            _employeeRepo
                .Setup(x => x.GetDtoById(1, CancellationToken.None))
                .ReturnsAsync(
                    new EmployeeDto
                    {
                        Id = 1,
                        Name = "Alice",
                        Role = EmployeeRole.SalesRep,
                    }
                );

            var result = await _getByIdHandler.Handle(
                new GetEmployeeByIdQuery(1),
                CancellationToken.None
            );

            Assert.Multiple(() =>
            {
                Assert.That(result, Is.Not.Null);
                Assert.That(result.Name, Is.EqualTo("Alice"));
            });
        }

        [Test]
        public async Task GetAllEmployees_ReturnsList()
        {
            var list = new List<EmployeeDto>
            {
                new()
                {
                    Id = 1,
                    Name = "Alice",
                    Role = EmployeeRole.SalesRep,
                },
                new()
                {
                    Id = 2,
                    Name = "Bob",
                    Role = EmployeeRole.SalesManager,
                },
            };
            _employeeRepo
                .Setup(x => x.GetAll(1, 50, CancellationToken.None))
                .ReturnsAsync(new PagedResult<EmployeeDto>(list, 1, 50, list.Count));

            var result = await _getAllHandler.Handle(
                new GetAllEmployeesQuery(1, 50),
                CancellationToken.None
            );

            Assert.Multiple(() =>
            {
                Assert.That(result.Items, Has.Count.EqualTo(2));
                Assert.That(result.TotalCount, Is.EqualTo(2));
                Assert.That(result.Items.Any(e => e.Name == "Alice"));
            });
        }

        [Test]
        public async Task GetInactiveEmployees_ReturnsInactiveList()
        {
            var list = new List<EmployeeDto>
            {
                new()
                {
                    Id = 1,
                    Name = "Inactive Alice",
                    Role = EmployeeRole.SalesRep,
                },
            };
            _employeeRepo
                .Setup(x => x.GetAll(1, 10, CancellationToken.None, "inactive", true))
                .ReturnsAsync(new PagedResult<EmployeeDto>(list, 1, 10, list.Count));

            var result = await _getInactiveHandler.Handle(
                new GetInactiveEmployeesQuery(1, 10, "inactive"),
                CancellationToken.None
            );

            Assert.Multiple(() =>
            {
                Assert.That(result.Items, Has.Count.EqualTo(1));
                Assert.That(result.TotalCount, Is.EqualTo(1));
                Assert.That(result.Items[0].Name, Is.EqualTo("Inactive Alice"));
            });

            _employeeRepo.Verify(
                x => x.GetAll(1, 10, CancellationToken.None, "inactive", true),
                Times.Once
            );
        }

        [Test]
        public async Task GetCurrentEmployee_ReturnsCurrentEmployee()
        {
            _currentUser.Setup(x => x.EmployeeId).Returns(7);
            _employeeRepo
                .Setup(x => x.GetDtoById(7, CancellationToken.None))
                .ReturnsAsync(
                    new EmployeeDto
                    {
                        Id = 7,
                        Name = "Current User",
                        Role = EmployeeRole.SalesRep,
                        Email = "current@test.com",
                    }
                );

            var result = await _getCurrentEmployeeHandler.Handle(
                new GetCurrentEmployeeQuery(),
                CancellationToken.None
            );

            Assert.Multiple(() =>
            {
                Assert.That(result.Id, Is.EqualTo(7));
                Assert.That(result.Name, Is.EqualTo("Current User"));
            });
        }

        [Test]
        public async Task GetCurrentTeam_AsManager_ReturnsManagedEmployees()
        {
            _currentUser.Setup(x => x.Role).Returns(EmployeeRole.SalesManager);
            _currentUser.Setup(x => x.EmployeeId).Returns(3);
            var team = new List<EmployeeDto>
            {
                new()
                {
                    Id = 11,
                    Name = "Rep One",
                    Role = EmployeeRole.SalesRep,
                },
                new()
                {
                    Id = 12,
                    Name = "Rep Two",
                    Role = EmployeeRole.SalesRep,
                },
            };

            _employeeRepo
                .Setup(x => x.GetByManagerId(3, 1, 500, CancellationToken.None))
                .ReturnsAsync(new PagedResult<EmployeeDto>(team, 1, 500, team.Count));

            var result = await _getCurrentTeamHandler.Handle(
                new GetCurrentTeamQuery(1, 500),
                CancellationToken.None
            );

            Assert.That(result.Items.Select(x => x.Id), Is.EquivalentTo(new[] { 11L, 12L }));
        }

        [Test]
        public async Task GetCurrentTeam_AsSalesRep_ReturnsPeerTeam()
        {
            _currentUser.Setup(x => x.Role).Returns(EmployeeRole.SalesRep);
            _currentUser.Setup(x => x.EmployeeId).Returns(8);
            _employeeRepo
                .Setup(x => x.GetById(8, CancellationToken.None))
                .ReturnsAsync(
                    new Employee
                    {
                        Id = 8,
                        Role = EmployeeRole.SalesRep,
                        ManagerId = 2,
                    }
                );

            var peers = new List<EmployeeDto>
            {
                new()
                {
                    Id = 8,
                    Name = "Rep Self",
                    Role = EmployeeRole.SalesRep,
                },
                new()
                {
                    Id = 9,
                    Name = "Rep Peer",
                    Role = EmployeeRole.SalesRep,
                },
            };

            _employeeRepo
                .Setup(x => x.GetByManagerId(2, 1, 500, CancellationToken.None))
                .ReturnsAsync(new PagedResult<EmployeeDto>(peers, 1, 500, peers.Count));

            var result = await _getCurrentTeamHandler.Handle(
                new GetCurrentTeamQuery(1, 500),
                CancellationToken.None
            );

            Assert.That(
                result.Items.Select(x => x.Name),
                Is.EquivalentTo(new[] { "Rep Self", "Rep Peer" })
            );
        }

        [Test]
        public async Task AssignManager_CallsRepository()
        {
            var employee = new Employee() { Id = 1, Role = EmployeeRole.SalesRep };
            var manager = new Employee() { Id = 10, Role = EmployeeRole.SalesManager };

            _employeeRepo.Setup(x => x.GetById(1, CancellationToken.None)).ReturnsAsync(employee);
            _employeeRepo.Setup(x => x.GetById(10, CancellationToken.None)).ReturnsAsync(manager);
            _employeeRepo
                .Setup(x => x.AssignManager(1, 10, CancellationToken.None))
                .ReturnsAsync(1);

            var command = new AssignManagerCommand(1, 10);

            await _assignManagerHandler.Handle(command, CancellationToken.None);

            _employeeRepo.Verify(x => x.AssignManager(1, 10, CancellationToken.None), Times.Once);
        }

        [Test]
        public void AssignManager_ThrowsIfEmployeeNotFound()
        {
            _employeeRepo
                .Setup(x => x.GetById(1, CancellationToken.None))
                .ReturnsAsync((Employee?)null);

            var command = new AssignManagerCommand(1, 10);

            Assert.ThrowsAsync<NotFoundException>(() =>
                _assignManagerHandler.Handle(command, CancellationToken.None)
            );
        }

        [Test]
        public async Task AssignProduct_CallsRepository()
        {
            var employee = new Employee() { Id = 1, Role = EmployeeRole.SalesRep };

            _employeeRepo.Setup(x => x.GetById(1, CancellationToken.None)).ReturnsAsync(employee);
            _employeeRepo
                .Setup(x => x.AssignProduct(1, 20, CancellationToken.None))
                .ReturnsAsync(1);

            _productRepo
                .Setup(x => x.GetById(20, CancellationToken.None))
                .ReturnsAsync(
                    new Product
                    {
                        Id = 20,
                        Name = "Product Test",
                        Description = "",
                        Price = 50m,
                    }
                );

            var command = new AssignProductCommand(1, 20);

            await _assignProductHandler.Handle(command, CancellationToken.None);

            _employeeRepo.Verify(x => x.AssignProduct(1, 20, CancellationToken.None), Times.Once);
        }

        [Test]
        public async Task AssignProduct_ManagerCanAssignDirectReport()
        {
            _currentUser.Setup(x => x.Role).Returns(EmployeeRole.SalesManager);
            _currentUser.Setup(x => x.EmployeeId).Returns(10);

            var employee = new Employee()
            {
                Id = 1,
                Role = EmployeeRole.SalesRep,
                ManagerId = 10,
            };

            _employeeRepo.Setup(x => x.GetById(1, CancellationToken.None)).ReturnsAsync(employee);
            _employeeRepo
                .Setup(x => x.IsManagedBy(1, 10, CancellationToken.None))
                .ReturnsAsync(true);
            _employeeRepo
                .Setup(x => x.AssignProduct(1, 20, CancellationToken.None))
                .ReturnsAsync(1);

            _productRepo
                .Setup(x => x.GetById(20, CancellationToken.None))
                .ReturnsAsync(
                    new Product
                    {
                        Id = 20,
                        Name = "Product Test",
                        Description = "",
                        Price = 50m,
                    }
                );

            await _assignProductHandler.Handle(
                new AssignProductCommand(1, 20),
                CancellationToken.None
            );

            _employeeRepo.Verify(x => x.AssignProduct(1, 20, CancellationToken.None), Times.Once);
        }

        [Test]
        public void AssignProduct_ManagerCannotAssignOtherTeamsRep()
        {
            _currentUser.Setup(x => x.Role).Returns(EmployeeRole.SalesManager);
            _currentUser.Setup(x => x.EmployeeId).Returns(10);

            _employeeRepo
                .Setup(x => x.GetById(1, CancellationToken.None))
                .ReturnsAsync(
                    new Employee()
                    {
                        Id = 1,
                        Role = EmployeeRole.SalesRep,
                        ManagerId = 22,
                    }
                );
            _employeeRepo
                .Setup(x => x.IsManagedBy(1, 10, CancellationToken.None))
                .ReturnsAsync(false);

            _productRepo
                .Setup(x => x.GetById(20, CancellationToken.None))
                .ReturnsAsync(
                    new Product
                    {
                        Id = 20,
                        Name = "Product Test",
                        Description = "",
                        Price = 50m,
                    }
                );

            Assert.ThrowsAsync<ForbiddenException>(() =>
                _assignProductHandler.Handle(
                    new AssignProductCommand(1, 20),
                    CancellationToken.None
                )
            );
        }

        [Test]
        public void AssignProduct_ThrowsIfEmployeeNotFound()
        {
            _employeeRepo
                .Setup(x => x.GetById(1, CancellationToken.None))
                .ReturnsAsync((Employee?)null);

            _productRepo
                .Setup(x => x.GetById(20, CancellationToken.None))
                .ReturnsAsync(
                    new Product
                    {
                        Id = 20,
                        Name = "Product Test",
                        Description = "",
                        Price = 50m,
                    }
                );

            var command = new AssignProductCommand(1, 20);

            Assert.ThrowsAsync<NotFoundException>(() =>
                _assignProductHandler.Handle(command, CancellationToken.None)
            );
        }
    }
}
