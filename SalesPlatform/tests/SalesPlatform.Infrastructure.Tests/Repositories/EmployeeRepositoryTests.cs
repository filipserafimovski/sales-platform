using SalesPlatform.Domain.Entities;
using SalesPlatform.Domain.Enums;
using SalesPlatform.Infrastructure.Data;
using SalesPlatform.Infrastructure.Data.Repositories;

namespace SalesPlatform.Infrastructure.Tests.Repositories
{
    [TestFixture]
    [NonParallelizable]
    public class EmployeeRepositoryTests
    {
        private DbConnectionFactory _factory = null!;
        private UnitOfWork _unitOfWork = null!;

        private Repository _repository = null!;

        [SetUp]
        public async Task SetUp()
        {
            _factory = new DbConnectionFactory("SALESPLATFORM_TEST_DB_CONNECTION");
            _unitOfWork = await UnitOfWork.CreateAsync(_factory);

            _repository = new Repository(_unitOfWork, _factory);
        }

        [TearDown]
        public async Task TearDown()
        {
            var sql = $"""
                SET FOREIGN_KEY_CHECKS=0;
                TRUNCATE TABLE analytics_ActivityReports;
                TRUNCATE TABLE analytics_Leaderboard;
                TRUNCATE TABLE sales_NoCallList;
                TRUNCATE TABLE operations_OrderItems;
                TRUNCATE TABLE operations_Orders;
                TRUNCATE TABLE sales_FollowUps;
                TRUNCATE TABLE sales_Leads;
                TRUNCATE TABLE sales_Contacts;
                TRUNCATE TABLE operations_Companies;
                TRUNCATE TABLE operations_Products;
                TRUNCATE TABLE operations_Employees;
                SET FOREIGN_KEY_CHECKS=1;
                """;

            await using var db = await _factory.OpenConnectionAsync();
            await using var cmd = db.CreateCommand(sql);

            await cmd.ExecuteNonQueryAsync();

            await _unitOfWork.DisposeAsync();
        }

        [Test]
        public async Task CreateAndGetById_Works()
        {
            var employee = new Employee
            {
                Name = "Alice Employee",
                Role = EmployeeRole.SalesRep,
                Email = "alice@test.com",
                PasswordHash = string.Empty,
                CreatedAt = DateTime.UtcNow,
            };

            var id = await _repository.Employees.Create(employee, CancellationToken.None);
            var fetched = await _repository.Employees.GetById(id, CancellationToken.None);

            Assert.Multiple(() =>
            {
                Assert.That(fetched, Is.Not.Null);
                Assert.That(fetched!.Name, Is.EqualTo(employee.Name));
                Assert.That(fetched.Email, Is.EqualTo(employee.Email));
            });
        }

        [Test]
        public async Task GetAll_ReturnsAllEmployees()
        {
            await _repository.Employees.Create(
                new Employee
                {
                    Name = "Emp1",
                    Role = EmployeeRole.SalesManager,
                    Email = "emp1@test.com",
                    PasswordHash = string.Empty,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );
            await _repository.Employees.Create(
                new Employee
                {
                    Name = "Emp2",
                    Role = EmployeeRole.SalesManager,
                    Email = "emp2@test.com",
                    PasswordHash = string.Empty,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );

            var list = await _repository.Employees.GetAll(1, 50, CancellationToken.None);

            Assert.Multiple(() =>
            {
                Assert.That(list.Items, Has.Count.EqualTo(2));
                Assert.That(list.TotalCount, Is.EqualTo(2));
                Assert.That(list.Items.Any(e => e.Name == "Emp1"));
                Assert.That(list.Items.Any(e => e.Name == "Emp2"));
            });
        }

        [Test]
        public async Task Update_Works()
        {
            var id = await _repository.Employees.Create(
                new Employee
                {
                    Name = "Bob",
                    Role = EmployeeRole.SalesRep,
                    Email = "bob@test.com",
                    PasswordHash = string.Empty,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );

            var employee = await _repository.Employees.GetById(id, CancellationToken.None);
            if (employee == null)
            {
                Assert.Fail();
                return;
            }

            await _repository.Employees.Update(
                new Employee()
                {
                    Id = employee.Id,
                    Name = "Robert",
                    Email = "robert@test.com",
                },
                CancellationToken.None
            );

            var fetched = await _repository.Employees.GetById(id, CancellationToken.None);
            Assert.Multiple(() =>
            {
                Assert.That(fetched!.Name, Is.EqualTo("Robert"));
                Assert.That(fetched.Email, Is.EqualTo("robert@test.com"));
            });
        }

        [Test]
        public async Task Delete_Works()
        {
            var id = await _repository.Employees.Create(
                new Employee
                {
                    Name = "Carol",
                    Role = EmployeeRole.Admin,
                    PasswordHash = string.Empty,
                    Email = "carol@test.com",
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );

            await _repository.Employees.Deactivate(id, CancellationToken.None);

            var fetched = await _repository.Employees.GetById(id, CancellationToken.None);
            Assert.That(fetched, Is.Null);
        }

        [Test]
        public async Task GetInactiveById_ReturnsInactiveEmployeeOnly()
        {
            var activeId = await _repository.Employees.Create(
                new Employee
                {
                    Name = "Active Employee",
                    Role = EmployeeRole.SalesRep,
                    PasswordHash = string.Empty,
                    Email = "active-inactive-check@test.com",
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );
            var inactiveId = await _repository.Employees.Create(
                new Employee
                {
                    Name = "Inactive Employee",
                    Role = EmployeeRole.SalesRep,
                    PasswordHash = string.Empty,
                    Email = "inactive-check@test.com",
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );
            await _repository.Employees.Deactivate(inactiveId, CancellationToken.None);

            var activeLookup = await _repository.Employees.GetInactiveById(
                activeId,
                CancellationToken.None
            );
            var inactiveLookup = await _repository.Employees.GetInactiveById(
                inactiveId,
                CancellationToken.None
            );

            Assert.Multiple(() =>
            {
                Assert.That(activeLookup, Is.Null);
                Assert.That(inactiveLookup, Is.Not.Null);
                Assert.That(inactiveLookup!.Id, Is.EqualTo(inactiveId));
            });
        }

        [Test]
        public async Task GetInactive_ReturnsInactiveEmployeesAndAppliesSearch()
        {
            var matchingId = await _repository.Employees.Create(
                new Employee
                {
                    Name = "Archived Revenue Rep",
                    Role = EmployeeRole.SalesRep,
                    PasswordHash = string.Empty,
                    Email = "archived-revenue@test.com",
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );
            var otherId = await _repository.Employees.Create(
                new Employee
                {
                    Name = "Archived Support Rep",
                    Role = EmployeeRole.SalesRep,
                    PasswordHash = string.Empty,
                    Email = "archived-support@test.com",
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );
            await _repository.Employees.Deactivate(matchingId, CancellationToken.None);
            await _repository.Employees.Deactivate(otherId, CancellationToken.None);

            var page = await _repository.Employees.GetAll(
                1,
                50,
                CancellationToken.None,
                "revenue",
                inactiveOnly: true
            );

            Assert.Multiple(() =>
            {
                Assert.That(page.Items, Has.Count.EqualTo(1));
                Assert.That(page.TotalCount, Is.EqualTo(1));
                Assert.That(page.Items[0].Id, Is.EqualTo(matchingId));
            });
        }

        [Test]
        public async Task Reactivate_ReactivatesInactiveEmployee()
        {
            var id = await _repository.Employees.Create(
                new Employee
                {
                    Name = "Inactive Reactivate",
                    Role = EmployeeRole.SalesRep,
                    PasswordHash = string.Empty,
                    Email = "inactive-reactivate@test.com",
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );
            await _repository.Employees.Deactivate(id, CancellationToken.None);

            var affectedRows = await _repository.Employees.Reactivate(id, CancellationToken.None);
            var activeEmployee = await _repository.Employees.GetById(id, CancellationToken.None);
            var inactiveEmployee = await _repository.Employees.GetInactiveById(
                id,
                CancellationToken.None
            );

            Assert.Multiple(() =>
            {
                Assert.That(affectedRows, Is.EqualTo(1));
                Assert.That(activeEmployee, Is.Not.Null);
                Assert.That(inactiveEmployee, Is.Null);
            });
        }

        [Test]
        public async Task AssignManager_Works()
        {
            var managerId = await _repository.Employees.Create(
                new Employee
                {
                    Name = "Carol",
                    Role = EmployeeRole.Admin,
                    PasswordHash = string.Empty,
                    Email = "carol@test.com",
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );

            var id = await _repository.Employees.Create(
                new Employee
                {
                    Name = "Mike",
                    Role = EmployeeRole.SalesRep,
                    PasswordHash = string.Empty,
                    Email = "mike@test.com",
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );

            await _repository.Employees.AssignManager(id, managerId, CancellationToken.None);

            var fetched = await _repository.Employees.GetById(id, CancellationToken.None);

            Assert.That(fetched, Is.Not.Null);
            Assert.That(fetched.ManagerId, Is.EqualTo(managerId));
        }

        [Test]
        public async Task AssignProduct_Works()
        {
            var id = await _repository.Employees.Create(
                new Employee
                {
                    Name = "Mike",
                    Role = EmployeeRole.SalesRep,
                    PasswordHash = string.Empty,
                    Email = "mike@test.com",
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );

            var productId = await _repository.Products.Create(
                new Product()
                {
                    Name = "TestProduct",
                    Description = "Test desc 123",
                    Price = 100,
                    CreatedAt = DateTime.Now,
                },
                CancellationToken.None
            );

            await _repository.Employees.AssignProduct(id, productId, CancellationToken.None);

            var fetched = await _repository.Employees.GetById(id, CancellationToken.None);

            Assert.That(fetched, Is.Not.Null);
            Assert.That(fetched.CurrentProductId, Is.EqualTo(productId));
        }

        [Test]
        public async Task CountAssignedToProduct_OnlyCountsActiveEmployees()
        {
            var productId = await _repository.Products.Create(
                new Product
                {
                    Name = "Assigned Product",
                    Description = "Used for assignment counting",
                    Price = 100,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );

            var activeEmployeeId = await _repository.Employees.Create(
                new Employee
                {
                    Name = "Active Rep",
                    Role = EmployeeRole.SalesRep,
                    PasswordHash = string.Empty,
                    Email = "active-rep@test.com",
                    CurrentProductId = productId,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );
            var inactiveEmployeeId = await _repository.Employees.Create(
                new Employee
                {
                    Name = "Inactive Rep",
                    Role = EmployeeRole.SalesRep,
                    PasswordHash = string.Empty,
                    Email = "inactive-rep@test.com",
                    CurrentProductId = productId,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );

            await _repository.Employees.Deactivate(inactiveEmployeeId, CancellationToken.None);

            var count = await _repository.Employees.CountAssignedToProduct(
                productId,
                CancellationToken.None
            );

            Assert.That(count, Is.EqualTo(1));
            Assert.That(
                await _repository.Employees.GetById(activeEmployeeId, CancellationToken.None),
                Is.Not.Null
            );
        }

        [Test]
        public async Task CountAssignedEmployees_IncludesInactiveAssignedEmployees()
        {
            var managerId = await _repository.Employees.Create(
                new Employee
                {
                    Name = "Assigned Manager",
                    Role = EmployeeRole.SalesManager,
                    PasswordHash = string.Empty,
                    Email = "assigned-manager@test.com",
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );
            var salesRepId = await _repository.Employees.Create(
                new Employee
                {
                    Name = "Assigned Rep",
                    Role = EmployeeRole.SalesRep,
                    PasswordHash = string.Empty,
                    Email = "assigned-rep@test.com",
                    ManagerId = managerId,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );
            await _repository.Employees.Deactivate(salesRepId, CancellationToken.None);

            var count = await _repository.Employees.CountAssignedEmployees(
                managerId,
                CancellationToken.None
            );

            Assert.That(count, Is.EqualTo(1));
        }

        [Test]
        public async Task HardDelete_RemovesInactiveEmployeeOnly()
        {
            var activeId = await _repository.Employees.Create(
                new Employee
                {
                    Name = "Active Hard Delete",
                    Role = EmployeeRole.SalesRep,
                    PasswordHash = string.Empty,
                    Email = "active-hard-delete@test.com",
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );
            var inactiveId = await _repository.Employees.Create(
                new Employee
                {
                    Name = "Inactive Hard Delete",
                    Role = EmployeeRole.SalesRep,
                    PasswordHash = string.Empty,
                    Email = "inactive-hard-delete@test.com",
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );
            await _repository.Employees.Deactivate(inactiveId, CancellationToken.None);

            var activeRows = await _repository.Employees.HardDelete(
                activeId,
                CancellationToken.None
            );
            var inactiveRows = await _repository.Employees.HardDelete(
                inactiveId,
                CancellationToken.None
            );
            var activeEmployee = await _repository.Employees.GetById(
                activeId,
                CancellationToken.None
            );
            var inactiveEmployee = await _repository.Employees.GetInactiveById(
                inactiveId,
                CancellationToken.None
            );

            Assert.Multiple(() =>
            {
                Assert.That(activeRows, Is.EqualTo(0));
                Assert.That(inactiveRows, Is.EqualTo(1));
                Assert.That(activeEmployee, Is.Not.Null);
                Assert.That(inactiveEmployee, Is.Null);
            });
        }

        [Test]
        public async Task Update_InactiveEmployee_DoesNotAffectRow()
        {
            var employee = new Employee
            {
                Name = "John Doe",
                Email = "john@test.com",
                Role = EmployeeRole.SalesRep,
                CreatedAt = DateTime.UtcNow,
                PasswordHash = "Continental",
            };
            var employeeId = await _repository.Employees.Create(employee, CancellationToken.None);
            await _repository.Employees.Deactivate(employeeId, CancellationToken.None);

            employee.Name = "John Wick";
            var affected = await _repository.Employees.Update(employee, CancellationToken.None);

            Assert.That(affected, Is.EqualTo(0), "Inactive employee should not be updated.");
        }

        [Test]
        public async Task GetAll_ReturnsRequestedPageOnly()
        {
            for (var i = 0; i < 3; i++)
            {
                await _repository.Employees.Create(
                    new Employee
                    {
                        Name = $"Emp{i}",
                        Role = EmployeeRole.SalesRep,
                        Email = $"emp{i}@test.com",
                        PasswordHash = string.Empty,
                        CreatedAt = DateTime.UtcNow.AddMinutes(i),
                    },
                    CancellationToken.None
                );
            }

            var page = await _repository.Employees.GetAll(2, 1, CancellationToken.None);

            Assert.Multiple(() =>
            {
                Assert.That(page.Items, Has.Count.EqualTo(1));
                Assert.That(page.TotalCount, Is.EqualTo(3));
                Assert.That(page.Page, Is.EqualTo(2));
                Assert.That(page.PageSize, Is.EqualTo(1));
                Assert.That(page.TotalPages, Is.EqualTo(3));
            });
        }
    }
}
