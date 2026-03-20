using SalesPlatform.Domain.Entities;
using SalesPlatform.Domain.Enums;
using SalesPlatform.Infrastructure.Data;
using SalesPlatform.Infrastructure.Data.Repositories;

namespace SalesPlatform.Infrastructure.Tests.Repositories
{
    [TestFixture]
    [NonParallelizable]
    public class AnalyticsRepositoryTests
    {
        private DbConnectionFactory _factory = null!;
        private UnitOfWork _unitOfWork = null!;

        private AnalyticsRepository _analyticsRepo = null!;
        private EmployeeRepository _employeeRepo = null!;
        private CompanyRepository _companyRepo = null!;
        private ContactRepository _contactRepo = null!;
        private LeadRepository _leadRepo = null!;
        private FollowUpRepository _followUpRepo = null!;
        private OrderRepository _orderRepo = null!;
        private OrderItemRepository _orderItemRepo = null!;
        private ProductRepository _productRepo = null!;

        private long _managerId;
        private long _salesRepId;

        [SetUp]
        public async Task SetUp()
        {
            _factory = new DbConnectionFactory("SALESPLATFORM_TEST_DB_CONNECTION");
            _unitOfWork = await UnitOfWork.CreateAsync(_factory);

            _analyticsRepo = new AnalyticsRepository(_unitOfWork);
            _employeeRepo = new EmployeeRepository(_unitOfWork);
            _companyRepo = new CompanyRepository(_unitOfWork);
            _contactRepo = new ContactRepository(_unitOfWork);
            _leadRepo = new LeadRepository(_unitOfWork);
            _followUpRepo = new FollowUpRepository(_unitOfWork);
            _orderRepo = new OrderRepository(_unitOfWork);
            _orderItemRepo = new OrderItemRepository(_unitOfWork);
            _productRepo = new ProductRepository(_unitOfWork);

            // Seed employees
            _managerId = await _employeeRepo.Create(
                new Employee
                {
                    Name = "Manager",
                    Email = "manager@test.com",
                    PasswordHash = string.Empty,
                    CreatedAt = DateTime.UtcNow,
                    Role = EmployeeRole.SalesManager,
                },
                CancellationToken.None
            );
            _salesRepId = await _employeeRepo.Create(
                new Employee
                {
                    Name = "Rep",
                    Role = EmployeeRole.SalesRep,
                    Email = "rep@test.com",
                    PasswordHash = string.Empty,
                    CreatedAt = DateTime.UtcNow,
                    ManagerId = _managerId,
                },
                CancellationToken.None
            );
            await _employeeRepo.AssignManager(_salesRepId, _managerId, CancellationToken.None);

            // Seed company
            var companyId = await _companyRepo.Create(
                new Company()
                {
                    Name = "TestCo",
                    Industry = CompanyIndustry.Finance,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );

            // Seed contact (reuse 1 across multiple leads for simplicity's sake)
            var contactId = await _contactRepo.Create(
                new Contact()
                {
                    CompanyId = companyId,
                    Name = "Contact",
                    Email = "contact@contact.com",
                    Phone = "",
                    CreatedBy = _salesRepId,
                    LastContactedOn = DateTime.UtcNow.AddDays(-36),
                    CreatedAt = DateTime.UtcNow.AddDays(-36),
                },
                CancellationToken.None
            );

            // Seed leads
            var leadId1 = await _leadRepo.Create(
                new Lead
                {
                    ContactId = contactId,
                    SalesRepId = _salesRepId,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );
            await _leadRepo.UpdateStatus(leadId1, LeadStatus.Won, CancellationToken.None);
            var leadId2 = await _leadRepo.Create(
                new Lead
                {
                    ContactId = contactId,
                    SalesRepId = _salesRepId,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );
            await _leadRepo.UpdateStatus(leadId2, LeadStatus.Lost, CancellationToken.None);

            // Seed follow-ups
            await _followUpRepo.Create(
                new FollowUp()
                {
                    LeadId = leadId1,
                    AssignedTo = _salesRepId,
                    DueAt = DateTime.UtcNow,
                    Notes = "abc",
                    CreatedAt = DateTime.UtcNow.AddHours(-20),
                },
                CancellationToken.None
            );
            await _followUpRepo.Create(
                new FollowUp()
                {
                    LeadId = leadId1,
                    AssignedTo = _salesRepId,
                    DueAt = DateTime.UtcNow.AddDays(-1),
                    Notes = "abc",
                    CreatedAt = DateTime.UtcNow.AddDays(-8),
                },
                CancellationToken.None
            );
            await _followUpRepo.Create(
                new FollowUp()
                {
                    LeadId = leadId2,
                    AssignedTo = _managerId,
                    DueAt = DateTime.UtcNow.AddDays(-1),
                    Notes = "abc",
                    CreatedAt = DateTime.UtcNow.AddDays(-8),
                },
                CancellationToken.None
            );

            // Seed product
            var productId = await _productRepo.Create(
                new Product()
                {
                    Name = "Product1",
                    Description = "Test Product",
                    Price = 25m,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );

            // Seed order & item
            var orderId = await _orderRepo.Create(
                new Order()
                {
                    SalesRepId = _salesRepId,
                    CreatedAt = DateTime.UtcNow,
                    LeadId = leadId1,
                    TotalAmount = 0,
                },
                CancellationToken.None
            );
            await _orderItemRepo.Create(
                new OrderItem()
                {
                    OrderId = orderId,
                    ProductId = productId,
                    Quantity = 2,
                    UnitPrice = 25m,
                },
                CancellationToken.None
            );
            await _orderRepo.UpdateTotalAmount(orderId, 50m, CancellationToken.None);
        }

        [TearDown]
        public async Task TearDown()
        {
            var sql = $"""
                    SET FOREIGN_KEY_CHECKS=0;
                    TRUNCATE TABLE operations_Companies;
                    TRUNCATE TABLE operations_Employees;
                    TRUNCATE TABLE operations_OrderItems;
                    TRUNCATE TABLE operations_Orders;
                    TRUNCATE TABLE operations_Products;
                    TRUNCATE TABLE sales_Contacts;
                    TRUNCATE TABLE sales_FollowUps;
                    TRUNCATE TABLE sales_Leads;
                    SET FOREIGN_KEY_CHECKS=1;
                """;

            await using var db = await _factory.OpenConnectionAsync();
            await using var cmd = db.CreateCommand(sql);
            await cmd.ExecuteNonQueryAsync();

            await _unitOfWork.DisposeAsync();
        }

        [Test]
        public async Task GetAverageFollowUpsUntilDecision_ReturnsCorrectAverage()
        {
            var avg = await _analyticsRepo.GetAverageFollowUpsUntilDecision(CancellationToken.None);

            Assert.That(avg, Is.EqualTo(1.5m).Within(0.01m));
        }

        [Test]
        public async Task GetDailyLoggedLeads_ReturnsCounts()
        {
            var list = await _analyticsRepo.GetDailyLoggedLeads(
                DateTime.UtcNow.AddDays(-1),
                DateTime.UtcNow.AddDays(1),
                CancellationToken.None,
                _salesRepId
            );

            Assert.That(list, Has.Count.EqualTo(1));
        }

        [Test]
        public async Task GetMonthlyLoggedLeads_ReturnsCounts()
        {
            var list = await _analyticsRepo.GetMonthlyLoggedLeads(
                DateTime.UtcNow.AddMonths(-1),
                DateTime.UtcNow.AddMonths(1),
                CancellationToken.None,
                _salesRepId
            );

            Assert.That(list, Has.Count.EqualTo(1));
            Assert.That(list[0].Count, Is.EqualTo(2));
        }

        [Test]
        public async Task GetHighestGrossingProducts_ReturnsProductRevenue()
        {
            var list = await _analyticsRepo.GetHighestGrossingProducts(
                1,
                DateTime.UtcNow.AddDays(-1),
                DateTime.UtcNow.AddDays(1),
                CancellationToken.None
            );

            Assert.That(list, Has.Count.EqualTo(1));
            Assert.That(list[0].Revenue, Is.EqualTo(50m));
        }

        [Test]
        public async Task GetRevenueByCompany_ReturnsRevenue()
        {
            var list = await _analyticsRepo.GetRevenueByCompany(
                DateTime.UtcNow.AddDays(-1),
                DateTime.UtcNow.AddDays(1),
                CancellationToken.None
            );

            Assert.That(list, Has.Count.EqualTo(1));
            Assert.That(list[0].Revenue, Is.EqualTo(50m));
        }

        [Test]
        public async Task GetRevenueBySalesRep_ReturnsRevenue()
        {
            var list = await _analyticsRepo.GetRevenueBySalesRep(
                DateTime.UtcNow.AddDays(-1),
                DateTime.UtcNow.AddDays(1),
                CancellationToken.None,
                _salesRepId
            );

            Assert.That(list, Has.Count.EqualTo(1));
            Assert.That(list[0].Revenue, Is.EqualTo(50m));
        }

        [Test]
        public async Task GetRevenueBySalesManager_ReturnsRevenue()
        {
            var list = await _analyticsRepo.GetRevenueBySalesManager(
                DateTime.UtcNow.AddDays(-1),
                DateTime.UtcNow.AddDays(1),
                CancellationToken.None,
                _managerId
            );

            Assert.That(list, Has.Count.EqualTo(1));
            Assert.That(list[0].Revenue, Is.EqualTo(50m));
        }

        [Test]
        public async Task GetRevenueByIndustry_ReturnsRevenue()
        {
            var list = await _analyticsRepo.GetRevenueByIndustry(
                DateTime.UtcNow.AddDays(-1),
                DateTime.UtcNow.AddDays(1),
                CancellationToken.None
            );

            Assert.That(list, Has.Count.EqualTo(1));
            Assert.That(list[0].Revenue, Is.EqualTo(50m));
        }

        [Test]
        public async Task InsertMonthlySummary_UpsertsCorrectly()
        {
            var year = 2025;
            var month = 1;
            var payload = """
                {"test": "value"}
                """;

            await _analyticsRepo.InsertMonthlySummary(year, month, payload, CancellationToken.None);

            var result = await _analyticsRepo.GetMonthlySummaryPayload(
                year,
                month,
                CancellationToken.None
            );

            Assert.That(result, Is.EqualTo(payload));
        }
    }
}
