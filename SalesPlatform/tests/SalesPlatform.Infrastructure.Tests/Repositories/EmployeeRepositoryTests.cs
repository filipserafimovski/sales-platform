using SalesPlatform.Domain.Enums;
using SalesPlatform.Domain.Entities;
using SalesPlatform.Infrastructure.Data;
using SalesPlatform.Infrastructure.Data.Repositories;

namespace SalesPlatform.Infrastructure.Tests.Repositories
{
    [TestFixture]
    [NonParallelizable]
    public class EmployeeRepositoryTests
    {
        protected DbConnectionFactory Factory = null!;
        protected EmployeeRepository Repo = null!;

        [SetUp]
        public void SetUp()
        {

            Factory = new DbConnectionFactory("SALESPLATFORM_TEST_DB_CONNECTION");
            Repo = new EmployeeRepository(Factory);
        }

        [TearDown]
        public async Task TearDown()
        {
            var sql = $"""
                SET FOREIGN_KEY_CHECKS=0;
                TRUNCATE TABLE operations_Employees;
                SET FOREIGN_KEY_CHECKS=1;
                """;

            await using var cmd = await Factory.CreateCommand(sql);
            await cmd.ExecuteNonQueryAsync();
        }

        [Test]
        public async Task CreateAndGetById_Works()
        {
            var employee = new Employee
            {
                Name = "Alice Employee",
                Role = EmployeeRole.SalesRep,
                Email = "alice@test.com",
                CreatedAt = DateTime.UtcNow
            };

            var id = await Repo.Create(employee);
            var fetched = await Repo.GetById(id);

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
            await Repo.Create(new Employee { Name = "Emp1", Role = EmployeeRole.SalesManager, Email = "emp1@test.com", CreatedAt = DateTime.UtcNow });
            await Repo.Create(new Employee { Name = "Emp2", Role = EmployeeRole.SalesManager, Email = "emp2@test.com", CreatedAt = DateTime.UtcNow });

            var list = await Repo.GetAll();

            Assert.Multiple(() =>
            {
                Assert.That(list, Has.Count.EqualTo(2));
                Assert.That(list.Any(e => e.Name == "Emp1"));
                Assert.That(list.Any(e => e.Name == "Emp2"));
            });
        }

        [Test]
        public async Task Update_Works()
        {
            var id = await Repo.Create(new Employee { Name = "Bob", Role = EmployeeRole.SalesRep, Email = "bob@test.com", CreatedAt = DateTime.UtcNow });

            var employee = await Repo.GetById(id);
            if (employee == null)
            {
                Assert.Fail();
                return;
            }

            employee.Name = "Robert";
            employee.Email = "robert@test.com";
            await Repo.Update(employee);

            var fetched = await Repo.GetById(id);
            Assert.Multiple(() =>
            {
                Assert.That(fetched!.Name, Is.EqualTo("Robert"));
                Assert.That(fetched.Email, Is.EqualTo("robert@test.com"));
            });
        }

        [Test]
        public async Task Delete_Works()
        {
            var id = await Repo.Create(new Employee { Name = "Carol", Role = EmployeeRole.Admin, Email = "carol@test.com", CreatedAt = DateTime.UtcNow });

            await Repo.Delete(id);

            var fetched = await Repo.GetById(id);
            Assert.That(fetched, Is.Null);
        }
    }
}
