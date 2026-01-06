using SalesPlatform.Domain.Enums;
using SalesPlatform.Domain.Entities;
using SalesPlatform.Infrastructure.Data;
using SalesPlatform.Infrastructure.Data.Repositories;

namespace SalesPlatform.Infrastructure.Tests.Repositories
{
    [TestFixture]
    [NonParallelizable]
    public class OrderRepositoryTests
    {
        private DbConnectionFactory _factory = null!;
        private OrderRepository _ordersRepo = null!;
        private CompanyRepository _companiesRepo = null!;
        private EmployeeRepository _employeesRepo = null!;

        private long _companyId;
        private long _salesRepId;

        [SetUp]
        public async Task SetUp()
        {
            _factory = new DbConnectionFactory("SALESPLATFORM_TEST_DB_CONNECTION");

            _companiesRepo = new CompanyRepository(_factory);
            _employeesRepo = new EmployeeRepository(_factory);
            _ordersRepo = new OrderRepository(_factory);

            _companyId = await _companiesRepo.Create(new Company
            {
                Name = "Order Test Company"
            });

            _salesRepId = await _employeesRepo.Create(new Employee
            {
                Name = "John Doe",
                Email = "john@test.com",
                Role = EmployeeRole.SalesRep,
                CreatedAt = DateTime.UtcNow
            });
        }

        [TearDown]
        public async Task TearDown()
        {
            var sql = """
            SET FOREIGN_KEY_CHECKS=0;
            TRUNCATE TABLE operations_OrderItems;
            TRUNCATE TABLE operations_Orders;
            TRUNCATE TABLE operations_Products;
            TRUNCATE TABLE operations_Employees;
            TRUNCATE TABLE operations_Companies;
            SET FOREIGN_KEY_CHECKS=1;
            """;

            await using var cmd = await _factory.CreateCommand(sql);
            await cmd.ExecuteNonQueryAsync();
        }

        [Test]
        public async Task CreateAndGetById_Works()
        {
            var order = new Order
            {
                CompanyId = _companyId,
                SalesRepId = _salesRepId,
                TotalAmount = 1500m,
                CreatedAt = DateTime.UtcNow
            };

            var id = await _ordersRepo.Create(order);
            var fetched = await _ordersRepo.GetById(id);

            Assert.Multiple(() =>
            {
                Assert.That(fetched, Is.Not.Null);
                Assert.That(fetched!.CompanyId, Is.EqualTo(_companyId));
                Assert.That(fetched.SalesRepId, Is.EqualTo(_salesRepId));
                Assert.That(fetched.TotalAmount, Is.EqualTo(1500m));
            });
        }

        [Test]
        public async Task GetAll_ReturnsOrders()
        {
            await _ordersRepo.Create(new Order
            {
                CompanyId = _companyId,
                SalesRepId = _salesRepId,
                TotalAmount = 100m,
                CreatedAt = DateTime.UtcNow
            });

            await _ordersRepo.Create(new Order
            {
                CompanyId = _companyId,
                SalesRepId = _salesRepId,
                TotalAmount = 200m,
                CreatedAt = DateTime.UtcNow
            });

            var orders = await _ordersRepo.GetAll();

            Assert.That(orders, Has.Count.EqualTo(2));
        }
    }
}