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

        private Repository _repository = null!;

        private long _managerId;
        private long _salesRepId;

        [SetUp]
        public async Task SetUp()
        {
            _factory = new DbConnectionFactory("SALESPLATFORM_TEST_DB_CONNECTION");
            _unitOfWork = await UnitOfWork.CreateAsync(_factory);

            _repository = new Repository(_unitOfWork, _factory);

            // Seed employees
            _managerId = await _repository.Employees.Create(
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
            _salesRepId = await _repository.Employees.Create(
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
            await _repository.Employees.AssignManager(
                _salesRepId,
                _managerId,
                CancellationToken.None
            );

            // Seed company
            var companyId = await _repository.Companies.Create(
                new Company()
                {
                    Name = "TestCo",
                    Industry = CompanyIndustry.Finance,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );

            // Seed contact (reuse 1 across multiple leads for simplicity's sake)
            var contactId = await _repository.Contacts.Create(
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
            var leadId1 = await _repository.Leads.Create(
                new Lead
                {
                    ContactId = contactId,
                    SalesRepId = _salesRepId,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );
            await _repository.Leads.UpdateStatus(leadId1, LeadStatus.Won, CancellationToken.None);
            var leadId2 = await _repository.Leads.Create(
                new Lead
                {
                    ContactId = contactId,
                    SalesRepId = _salesRepId,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );
            await _repository.Leads.UpdateStatus(leadId2, LeadStatus.Lost, CancellationToken.None);

            // Seed follow-ups
            await _repository.FollowUps.Create(
                new FollowUp()
                {
                    LeadId = leadId1,
                    AssignedTo = _salesRepId,
                    DueAt = DateTime.UtcNow,
                    Notes = "abc",
                    CreatedAt = DateTime.UtcNow.AddHours(-20),
                    CompletedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );
            await _repository.FollowUps.Create(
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
            await _repository.FollowUps.Create(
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
            var productId = await _repository.Products.Create(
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
            var orderId = await _repository.Orders.Create(
                new Order()
                {
                    SalesRepId = _salesRepId,
                    OverseenByManagerId = _managerId,
                    CreatedAt = DateTime.UtcNow,
                    LeadId = leadId1,
                    TotalAmount = 0,
                },
                CancellationToken.None
            );
            await _repository.OrderItems.Create(
                new OrderItem()
                {
                    OrderId = orderId,
                    ProductId = productId,
                    Quantity = 2,
                    UnitPrice = 25m,
                },
                CancellationToken.None
            );
            await _repository.Orders.UpdateTotalAmount(orderId, 50m, CancellationToken.None);
        }

        [TearDown]
        public async Task TearDown()
        {
            var sql = $"""
                    SET FOREIGN_KEY_CHECKS=0;
                    TRUNCATE TABLE analytics_ActivityReports;
                    TRUNCATE TABLE analytics_Leaderboard;
                    TRUNCATE TABLE analytics_MonthlySummaries;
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
            var avg = await _repository.Analytics.GetAverageFollowUpsUntilDecision(
                CancellationToken.None
            );

            Assert.That(avg, Is.EqualTo(1.5m).Within(0.01m));
        }

        [Test]
        public async Task GetDailyLoggedLeads_ReturnsCounts()
        {
            var list = await _repository.Analytics.GetDailyLoggedLeads(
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
            var list = await _repository.Analytics.GetMonthlyLoggedLeads(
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
            var list = await _repository.Analytics.GetHighestGrossingProducts(
                1,
                DateTime.UtcNow.AddDays(-1),
                DateTime.UtcNow.AddDays(1),
                CancellationToken.None
            );

            Assert.That(list, Has.Count.EqualTo(1));
            Assert.That(list[0].Revenue, Is.EqualTo(50m));
        }

        [Test]
        public async Task GetRevenueByIndustry_WithCustomIndustry_GroupsByCustomIndustryName()
        {
            var companyId = await _repository.Companies.Create(
                new Company()
                {
                    Name = "Custom Industry Co",
                    Industry = CompanyIndustry.Other,
                    CustomIndustryName = "Biotechnology",
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );
            var contactId = await _repository.Contacts.Create(
                new Contact()
                {
                    CompanyId = companyId,
                    Name = "Custom Contact",
                    Email = "custom-industry@test.com",
                    CreatedBy = _salesRepId,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );
            var leadId = await _repository.Leads.Create(
                new Lead()
                {
                    ContactId = contactId,
                    SalesRepId = _salesRepId,
                    CreatedAt = DateTime.UtcNow,
                    Status = LeadStatus.Won,
                },
                CancellationToken.None
            );
            await _repository.Orders.Create(
                new Order()
                {
                    SalesRepId = _salesRepId,
                    OverseenByManagerId = _managerId,
                    CreatedAt = DateTime.UtcNow,
                    LeadId = leadId,
                    TotalAmount = 75m,
                },
                CancellationToken.None
            );

            var list = await _repository.Analytics.GetRevenueByIndustry(
                DateTime.UtcNow.AddDays(-1),
                DateTime.UtcNow.AddDays(1),
                CancellationToken.None
            );

            var customIndustry = list.Single(item => item.Industry == "Biotechnology");
            Assert.That(customIndustry.Revenue, Is.EqualTo(75m));
        }

        [Test]
        public async Task GetRevenueByCompany_ReturnsRevenue()
        {
            var list = await _repository.Analytics.GetRevenueByCompany(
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
            var list = await _repository.Analytics.GetRevenueBySalesRep(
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
            var list = await _repository.Analytics.GetRevenueBySalesManager(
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
            var list = await _repository.Analytics.GetRevenueByIndustry(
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

            await _repository.Analytics.InsertMonthlySummary(
                year,
                month,
                payload,
                CancellationToken.None
            );

            var result = await _repository.Analytics.GetMonthlySummaryPayload(
                year,
                month,
                CancellationToken.None
            );

            Assert.That(result, Is.EqualTo(payload));
        }

        [Test]
        public async Task GetQuarterlyLeaderboard_ReturnsRankedRows()
        {
            var (start, end) = Application.Common.DateTimeHelpers.GetCurrentQuarter();

            await _repository.Analytics.UpsertQuarterlyLeaderboard(
                start,
                end,
                CancellationToken.None
            );

            var result = await _repository.Analytics.GetQuarterlyLeaderboard(
                start,
                10,
                CancellationToken.None
            );

            Assert.That(result, Has.Count.EqualTo(1));
            Assert.Multiple(() =>
            {
                Assert.That(result[0].EmployeeId, Is.EqualTo(_salesRepId));
                Assert.That(result[0].EmployeeName, Is.EqualTo("Rep"));
                Assert.That(result[0].ManagerId, Is.EqualTo(_managerId));
                Assert.That(result[0].ManagerName, Is.EqualTo("Manager"));
                Assert.That(result[0].Revenue, Is.EqualTo(50m));
                Assert.That(result[0].Rank, Is.EqualTo(1));
            });
        }

        [Test]
        public async Task ActivityReportEntry_Lifecycle_IsPersisted()
        {
            var reportId = Guid.NewGuid().ToString("D");
            var startDate = DateTime.UtcNow.AddDays(-7);
            var endDate = DateTime.UtcNow;

            await _repository.Analytics.CreateActivityReportEntry(
                reportId,
                _salesRepId,
                _managerId,
                startDate,
                endDate,
                CancellationToken.None
            );

            await _repository.Analytics.MarkActivityReportProcessing(
                reportId,
                CancellationToken.None
            );
            await _repository.Analytics.MarkActivityReportCompleted(
                reportId,
                "/tmp/report.csv",
                "report.csv",
                CancellationToken.None
            );

            var result = await _repository.Analytics.GetActivityReportById(
                reportId,
                CancellationToken.None
            );

            Assert.That(result, Is.Not.Null);
            Assert.Multiple(() =>
            {
                Assert.That(result!.Status, Is.EqualTo(ActivityReportStatus.Completed));
                Assert.That(result.FilePath, Is.EqualTo("/tmp/report.csv"));
                Assert.That(result.FileName, Is.EqualTo("report.csv"));
                Assert.That(result.ErrorMessage, Is.Null);
                Assert.That(result.CompletedAt, Is.Not.Null);
            });
        }

        [Test]
        public async Task GetActivityReportsRequestedBy_ReturnsPersistedReports()
        {
            var reportId = Guid.NewGuid().ToString("D");
            var startDate = DateTime.UtcNow.AddDays(-7);
            var endDate = DateTime.UtcNow;

            await _repository.Analytics.CreateActivityReportEntry(
                reportId,
                _salesRepId,
                _managerId,
                startDate,
                endDate,
                CancellationToken.None
            );

            await _repository.Analytics.MarkActivityReportCompleted(
                reportId,
                "/tmp/requested-report.csv",
                "requested-report.csv",
                CancellationToken.None
            );

            var reports = await _repository.Analytics.GetActivityReportsRequestedBy(
                _managerId,
                1,
                50,
                CancellationToken.None
            );

            Assert.That(reports.Items, Has.Count.EqualTo(1));
            Assert.Multiple(() =>
            {
                Assert.That(reports.Items[0].ReportId, Is.EqualTo(reportId));
                Assert.That(reports.Items[0].RequestedBy, Is.EqualTo(_managerId));
                Assert.That(reports.Items[0].EmployeeId, Is.EqualTo(_salesRepId));
                Assert.That(reports.Items[0].Status, Is.EqualTo(ActivityReportStatus.Completed));
                Assert.That(reports.Items[0].FileName, Is.EqualTo("requested-report.csv"));
            });
        }

        [Test]
        public async Task GetActivityReport_ReturnsPitchCloseAndCompletedFollowUpRows()
        {
            var list = await _repository.Analytics.GetActivityReport(
                _salesRepId,
                DateTime.UtcNow.AddDays(-1),
                DateTime.UtcNow.AddDays(1),
                CancellationToken.None
            );

            Assert.That(list, Has.Count.EqualTo(4));
            Assert.Multiple(() =>
            {
                Assert.That(list.Count(x => x.ActivityType == "Pitch"), Is.EqualTo(2));
                Assert.That(list.Count(x => x.ActivityType == "Close"), Is.EqualTo(1));
                Assert.That(list.Count(x => x.ActivityType == "FollowUp"), Is.EqualTo(1));
            });
        }
    }
}
