using Microsoft.Extensions.Logging;
using Moq;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Employee.Commands;
using SalesPlatform.Application.Employee.Handlers;
using SalesPlatform.Application.Employee.Queries;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Domain.Enums;
using SalesPlatform.Domain.Repositories;
using Entities = SalesPlatform.Domain.Entities;

namespace SalesPlatform.Application.Tests.Employee
{
    [TestFixture]
    public class EmployeeHandlersTests
    {
        private Mock<ICurrentUser> _currentUser = null!;
        private Mock<IEmployeeRepository> _repo = null!;
        private CreateEmployeeHandler _createHandler = null!;
        private UpdateEmployeeHandler _updateHandler = null!;
        private DeactivateEmployeeHandler _deactivateHandler = null!;
        private GetEmployeeByIdHandler _getByIdHandler = null!;
        private GetAllEmployeesHandler _getAllHandler = null!;
        private AssignManagerHandler _assignManagerHandler = null!;
        private AssignProductHandler _assignProductHandler = null!;

        [SetUp]
        public void SetUp()
        {
            _currentUser = new Mock<ICurrentUser>();
            _currentUser.Setup(x => x.Role).Returns(EmployeeRole.Admin);

            _repo = new Mock<IEmployeeRepository>();
            _createHandler = new CreateEmployeeHandler(
                new Mock<ILogger<CreateEmployeeHandler>>().Object,
                _currentUser.Object,
                _repo.Object
            );
            _updateHandler = new UpdateEmployeeHandler(
                new Mock<ILogger<UpdateEmployeeHandler>>().Object,
                _currentUser.Object,
                _repo.Object
            );
            _deactivateHandler = new DeactivateEmployeeHandler(
                new Mock<ILogger<DeactivateEmployeeHandler>>().Object,
                _currentUser.Object,
                _repo.Object
            );
            _getByIdHandler = new GetEmployeeByIdHandler(
                new Mock<ILogger<GetEmployeeByIdHandler>>().Object,
                _currentUser.Object,
                _repo.Object
            );
            _getAllHandler = new GetAllEmployeesHandler(
                new Mock<ILogger<GetAllEmployeesHandler>>().Object,
                _currentUser.Object,
                _repo.Object
            );
            _assignManagerHandler = new AssignManagerHandler(
                new Mock<ILogger<AssignManagerHandler>>().Object,
                _currentUser.Object,
                _repo.Object
            );
            _assignProductHandler = new AssignProductHandler(
                new Mock<ILogger<AssignProductHandler>>().Object,
                _currentUser.Object,
                _repo.Object
            );
        }

        [Test]
        public async Task CreateEmployee_ReturnsId()
        {
            _repo.Setup(x => x.Create(It.IsAny<Entities.Employee>())).ReturnsAsync(101L);

            var command = new CreateEmployeeCommand(
                "Alice",
                "alice@test.com",
                "Alice123!",
                EmployeeRole.SalesRep
            );
            var result = await _createHandler.Handle(command);

            _repo.Verify(
                x =>
                    x.Create(
                        It.Is<Entities.Employee>(e =>
                            e.Name == "Alice"
                            && e.Email == "alice@test.com"
                            && e.Role == EmployeeRole.SalesRep
                        )
                    ),
                Times.Once
            );
            Assert.That(result, Is.EqualTo(101L));
        }

        [Test]
        public void UpdateEmployee_ThrowsIfNotFound()
        {
            _repo.Setup(x => x.GetById(1)).ReturnsAsync((Entities.Employee?)null);

            var command = new UpdateEmployeeCommand(
                1,
                "NewName",
                "email@test.com",
                EmployeeRole.SalesRep
            );

            Assert.ThrowsAsync<NotFoundException>(() => _updateHandler.Handle(command));
        }

        [Test]
        public void DeleteEmployee_ThrowsIfNotFound()
        {
            _repo.Setup(x => x.GetById(1)).ReturnsAsync((Entities.Employee?)null);

            var command = new DeactivateEmployeeCommand(1);

            Assert.ThrowsAsync<NotFoundException>(() => _deactivateHandler.Handle(command));
        }

        [Test]
        public async Task GetEmployeeById_ReturnsEmployee()
        {
            _repo
                .Setup(x => x.GetById(1))
                .ReturnsAsync(
                    new Entities.Employee
                    {
                        Id = 1,
                        Name = "Alice",
                        Role = EmployeeRole.SalesRep,
                    }
                );

            var result = await _getByIdHandler.Handle(new GetEmployeeByIdQuery(1));

            Assert.Multiple(() =>
            {
                Assert.That(result, Is.Not.Null);
                Assert.That(result.Name, Is.EqualTo("Alice"));
            });
        }

        [Test]
        public async Task GetAllEmployees_ReturnsList()
        {
            var list = new List<Entities.Employee>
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
            _repo.Setup(x => x.GetAll()).ReturnsAsync(list);

            var result = await _getAllHandler.Handle(new GetAllEmployeesQuery());

            Assert.Multiple(() =>
            {
                Assert.That(result, Has.Count.EqualTo(2));
                Assert.That(result.Any(e => e.Name == "Alice"));
            });
        }

        [Test]
        public async Task AssignManager_CallsRepository()
        {
            var employee = new Entities.Employee { Id = 1, Role = EmployeeRole.SalesRep };

            _repo.Setup(x => x.GetById(1)).ReturnsAsync(employee);
            _repo.Setup(x => x.AssignManager(1, 10)).ReturnsAsync(1);

            var command = new AssignManagerCommand(1, 10);

            await _assignManagerHandler.Handle(command);

            _repo.Verify(x => x.AssignManager(1, 10), Times.Once);
        }

        [Test]
        public void AssignManager_ThrowsIfEmployeeNotFound()
        {
            _repo.Setup(x => x.GetById(1)).ReturnsAsync((Entities.Employee?)null);

            var command = new AssignManagerCommand(1, 10);

            Assert.ThrowsAsync<NotFoundException>(() => _assignManagerHandler.Handle(command));
        }

        [Test]
        public async Task AssignProduct_CallsRepository()
        {
            var employee = new Entities.Employee { Id = 1, Role = EmployeeRole.SalesRep };

            _repo.Setup(x => x.GetById(1)).ReturnsAsync(employee);
            _repo.Setup(x => x.AssignProduct(1, 20)).ReturnsAsync(1);

            var command = new AssignProductCommand(1, 20);

            await _assignProductHandler.Handle(command);

            _repo.Verify(x => x.AssignProduct(1, 20), Times.Once);
        }

        [Test]
        public void AssignProduct_ThrowsIfEmployeeNotFound()
        {
            _repo.Setup(x => x.GetById(1)).ReturnsAsync((Entities.Employee?)null);

            var command = new AssignProductCommand(1, 20);

            Assert.ThrowsAsync<NotFoundException>(() => _assignProductHandler.Handle(command));
        }
    }
}
