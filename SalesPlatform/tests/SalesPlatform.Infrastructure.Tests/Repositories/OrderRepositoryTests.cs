using SalesPlatform.Domain.Entities;
using SalesPlatform.Domain.Enums;
using SalesPlatform.Infrastructure.Data;
using SalesPlatform.Infrastructure.Data.Repositories;

namespace SalesPlatform.Infrastructure.Tests.Repositories
{
    [TestFixture]
    [NonParallelizable]
    public class OrderRepositoryTests
    {
        private DbConnectionFactory _factory = null!;
        private UnitOfWork _unitOfWork = null!;

        private OrderRepository _ordersRepo = null!;
        private CompanyRepository _companiesRepo = null!;
        private ContactRepository _contactsRepo = null!;
        private LeadRepository _leadsRepo = null!;
        private EmployeeRepository _employeesRepo = null!;

        private long _companyId;
        private long _contactId;
        private long _leadId;
        private long _salesRepId;

        [SetUp]
        public async Task SetUp()
        {
            _factory = new DbConnectionFactory("SALESPLATFORM_TEST_DB_CONNECTION");
            _unitOfWork = await UnitOfWork.CreateAsync(_factory);

            _companiesRepo = new CompanyRepository(_unitOfWork);
            _contactsRepo = new ContactRepository(_unitOfWork);
            _leadsRepo = new LeadRepository(_unitOfWork);
            _employeesRepo = new EmployeeRepository(_unitOfWork);
            _ordersRepo = new OrderRepository(_unitOfWork);

            _companyId = await _companiesRepo.Create(
                new Company { Name = "Order Test Company" },
                CancellationToken.None
            );

            _salesRepId = await _employeesRepo.Create(
                new Employee
                {
                    Name = "John Doe",
                    Email = "john@test.com",
                    PasswordHash = string.Empty,
                    Role = EmployeeRole.SalesRep,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );

            _contactId = await _contactsRepo.Create(
                new Contact
                {
                    Name = "Alice",
                    Email = "alice@test.com",
                    CompanyId = _companyId,
                    CreatedAt = DateTime.UtcNow,
                    CreatedBy = _salesRepId,
                },
                CancellationToken.None
            );

            _leadId = await _leadsRepo.Create(
                new Lead
                {
                    ContactId = _contactId,
                    SalesRepId = _salesRepId,
                    Status = LeadStatus.Contacted,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );
        }

        [TearDown]
        public async Task TearDown()
        {
            var sql = """
                SET FOREIGN_KEY_CHECKS=0;
                TRUNCATE TABLE operations_OrderItems;
                TRUNCATE TABLE operations_Orders;
                TRUNCATE TABLE sales_Leads;
                TRUNCATE TABLE sales_Contacts;
                TRUNCATE TABLE operations_Employees;
                TRUNCATE TABLE operations_Companies;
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
            var order = new Order
            {
                LeadId = _leadId,
                SalesRepId = _salesRepId,
                TotalAmount = 1500m,
                CreatedAt = DateTime.UtcNow,
            };

            var id = await _ordersRepo.Create(order, CancellationToken.None);
            var fetched = await _ordersRepo.GetDtoById(id, CancellationToken.None);

            Assert.Multiple(() =>
            {
                Assert.That(fetched, Is.Not.Null);
                Assert.That(fetched!.LeadName, Is.EqualTo("Alice"));
                Assert.That(fetched.SalesRepName, Is.EqualTo("John Doe"));
                Assert.That(fetched.TotalAmount, Is.EqualTo(1500m));
            });
        }

        [Test]
        public async Task GetAll_ReturnsOrders()
        {
            await _ordersRepo.Create(
                new Order
                {
                    LeadId = _leadId,
                    SalesRepId = _salesRepId,
                    TotalAmount = 100m,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );

            await _ordersRepo.Create(
                new Order
                {
                    LeadId = _leadId,
                    SalesRepId = _salesRepId,
                    TotalAmount = 200m,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );

            var orders = await _ordersRepo.GetAll(CancellationToken.None);

            Assert.That(orders, Has.Count.EqualTo(2));
        }

        [Test]
        public async Task CreateAndUpdateTotalAmount_Works()
        {
            var order = new Order
            {
                LeadId = _leadId,
                SalesRepId = _salesRepId,
                CreatedAt = DateTime.UtcNow,
            };

            var id = await _ordersRepo.Create(order, CancellationToken.None);
            var fetched = await _ordersRepo.GetDtoById(id, CancellationToken.None);

            Assert.Multiple(() =>
            {
                Assert.That(fetched, Is.Not.Null);
                Assert.That(fetched!.LeadName, Is.EqualTo("Alice"));
                Assert.That(fetched.SalesRepName, Is.EqualTo("John Doe"));
                Assert.That(fetched.TotalAmount, Is.EqualTo(0));
            });

            await _ordersRepo.UpdateTotalAmount(id, 1500m, CancellationToken.None);
            var updated = await _ordersRepo.GetById(id, CancellationToken.None);

            Assert.That(updated, Is.Not.Null);
            Assert.That(updated.TotalAmount, Is.EqualTo(1500));
        }

        [Test]
        public async Task Delete_SetsIsDeleted_AndExcludesFromQueries()
        {
            var order = new Order
            {
                LeadId = _leadId,
                SalesRepId = _salesRepId,
                CreatedAt = DateTime.UtcNow,
            };
            var id = await _ordersRepo.Create(order, CancellationToken.None);

            var deletedRows = await _ordersRepo.Delete(id, CancellationToken.None);
            Assert.That(deletedRows, Is.EqualTo(1));

            var fetched = await _ordersRepo.GetById(id, CancellationToken.None);
            Assert.That(fetched, Is.Null);

            var all = await _ordersRepo.GetAll(CancellationToken.None);
            Assert.That(all.Any(o => o.Id == id), Is.False);
        }

        [Test]
        public async Task ExistsForLead_IgnoresDeletedOrders()
        {
            var order = new Order
            {
                LeadId = _leadId,
                SalesRepId = _salesRepId,
                CreatedAt = DateTime.UtcNow,
            };
            var id = await _ordersRepo.Create(order, CancellationToken.None);

            Assert.That(await _ordersRepo.ExistsForLead(_leadId, CancellationToken.None), Is.True);

            await _ordersRepo.Delete(id, CancellationToken.None);
            Assert.That(await _ordersRepo.ExistsForLead(_leadId, CancellationToken.None), Is.False);
        }

        [Test]
        public async Task GetBySalesReps_ExcludesDeletedOrders()
        {
            var order1 = new Order
            {
                LeadId = _leadId,
                SalesRepId = _salesRepId,
                CreatedAt = DateTime.UtcNow,
            };
            var id1 = await _ordersRepo.Create(order1, CancellationToken.None);

            var order2 = new Order
            {
                LeadId = _leadId,
                SalesRepId = _salesRepId,
                CreatedAt = DateTime.UtcNow,
            };
            var id2 = await _ordersRepo.Create(order2, CancellationToken.None);
            await _ordersRepo.Delete(id2, CancellationToken.None);

            var list = await _ordersRepo.GetBySalesReps([_salesRepId], CancellationToken.None);
            Assert.Multiple(() =>
            {
                Assert.That(list.Any(o => o.Id == id2), Is.False);
                Assert.That(list.Any(o => o.Id == id1), Is.True);
            });
        }

        [Test]
        public async Task UpdateTotalAmount_IgnoresDeletedOrder()
        {
            var order = new Order
            {
                LeadId = _leadId,
                SalesRepId = _salesRepId,
                CreatedAt = DateTime.UtcNow,
            };

            var id = await _ordersRepo.Create(order, CancellationToken.None);

            await _ordersRepo.Delete(id, CancellationToken.None);

            var rows = await _ordersRepo.UpdateTotalAmount(id, 999m, CancellationToken.None);

            Assert.That(rows, Is.EqualTo(0));
        }
    }
}
