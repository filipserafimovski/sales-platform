using Moq;
using SalesPlatform.Domain.Enums;
using SalesPlatform.Domain.Repositories;
using SalesPlatform.Application.Abstractions;
using Entities = SalesPlatform.Domain.Entities;
using SalesPlatform.Application.Employee.Queries;
using SalesPlatform.Application.Employee.Commands;
using SalesPlatform.Application.Employee.Handlers;
using SalesPlatform.Application.Exceptions;

namespace SalesPlatform.Application.Tests.Employee
{
    [TestFixture]
    public class EmployeeHandlersTests
    {
        private Mock<ICurrentUser> _currentUser = null!;
        private Mock<IEmployeeRepository> _repo = null!;
        private CreateEmployeeHandler _createHandler = null!;
        private UpdateEmployeeHandler _updateHandler = null!;
        private DeleteEmployeeHandler _deleteHandler = null!;
        private GetEmployeeByIdHandler _getByIdHandler = null!;
        private GetAllEmployeesHandler _getAllHandler = null!;

        [SetUp]
        public void SetUp()
        {
            _currentUser = new Mock<ICurrentUser>();
            _currentUser.Setup(x => x.Role).Returns(EmployeeRole.Admin);

            _repo = new Mock<IEmployeeRepository>();
            _createHandler = new CreateEmployeeHandler(_currentUser.Object, _repo.Object);
            _updateHandler = new UpdateEmployeeHandler(_currentUser.Object, _repo.Object);
            _deleteHandler = new DeleteEmployeeHandler(_currentUser.Object, _repo.Object);
            _getByIdHandler = new GetEmployeeByIdHandler(_currentUser.Object, _repo.Object);
            _getAllHandler = new GetAllEmployeesHandler(_currentUser.Object, _repo.Object);
        }

        [Test]
        public async Task CreateEmployee_ReturnsId()
        {
            _repo.Setup(x => x.Create(It.IsAny<Entities.Employee>())).ReturnsAsync(101L);

            var command = new CreateEmployeeCommand("Alice", "alice@test.com", "Alice123!", EmployeeRole.SalesRep);
            var result = await _createHandler.Handle(command);

            _repo.Verify(x => x.Create(It.Is<Entities.Employee>(e => 
                e.Name == "Alice" && 
                e.Email == "alice@test.com" &&
                e.Role == EmployeeRole.SalesRep)), Times.Once);
            Assert.That(result, Is.EqualTo(101L));
        }

        [Test]
        public void UpdateEmployee_ThrowsIfNotFound()
        {
            _repo.Setup(x => x.GetById(1)).ReturnsAsync((Entities.Employee?)null);

            var command = new UpdateEmployeeCommand(1, "NewName", "email@test.com", EmployeeRole.SalesRep);

            Assert.ThrowsAsync<NotFoundException>(() => _updateHandler.Handle(command));
        }

        [Test]
        public void DeleteEmployee_ThrowsIfNotFound()
        {
            _repo.Setup(x => x.GetById(1)).ReturnsAsync((Entities.Employee?)null);

            var command = new DeleteEmployeeCommand(1);

            Assert.ThrowsAsync<NotFoundException>(() => _deleteHandler.Handle(command));
        }

        [Test]
        public async Task GetEmployeeById_ReturnsEmployee()
        {
            _repo.Setup(x => x.GetById(1)).ReturnsAsync(new Entities.Employee { Id = 1, Name = "Alice", Role = EmployeeRole.SalesRep });

            var result = await _getByIdHandler.Handle(new GetEmployeeByIdQuery(1));

            Assert.Multiple(() =>
            {
                Assert.That(result, Is.Not.Null);
                Assert.That(result!.Name, Is.EqualTo("Alice"));
            });
        }

        [Test]
        public async Task GetAllEmployees_ReturnsList()
        {
            var list = new List<Entities.Employee>
            {
                new() { Id = 1, Name = "Alice", Role = EmployeeRole.SalesRep },
                new() { Id = 2, Name = "Bob", Role = EmployeeRole.SalesManager }
            };
            _repo.Setup(x => x.GetAll()).ReturnsAsync(list);

            var result = await _getAllHandler.Handle(new GetAllEmployeesQuery());

            Assert.Multiple(() =>
            {
                Assert.That(result, Has.Count.EqualTo(2));
                Assert.That(result.Any(e => e.Name == "Alice"));
            });
        }
    }
}