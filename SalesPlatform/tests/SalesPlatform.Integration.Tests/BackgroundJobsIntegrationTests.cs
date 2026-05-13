using Microsoft.Extensions.Logging.Abstractions;
using SalesPlatform.Application.Abstractions.Auth;
using SalesPlatform.Application.Analytics.Commands;
using SalesPlatform.Application.Analytics.Handlers;
using SalesPlatform.Application.Common;
using SalesPlatform.Application.Employees.Commands;
using SalesPlatform.Application.Employees.Handlers;
using SalesPlatform.Application.Leads.Commands;
using SalesPlatform.Application.Leads.Handlers;
using SalesPlatform.Domain.Entities;
using SalesPlatform.Domain.Enums;
using SalesPlatform.Infrastructure.Data.Repositories;

namespace SalesPlatform.Integration.Tests
{
    [TestFixture]
    [NonParallelizable]
    public class BackgroundJobsIntegrationTests : Helpers.BaseIntegrationTest
    {
        private long _employeeId;

        private Repository _repository = null!;

        [SetUp]
        public async Task SeedData()
        {
            _repository = new Repository(UnitOfWork, Factory);

            _employeeId = await _repository.Employees.Create(
                new Employee
                {
                    Name = "SalesRep Test",
                    Role = EmployeeRole.SalesRep,
                    Email = "rep@test.com",
                    PasswordHash = string.Empty,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );
        }

        [Test]
        public async Task ClearInactiveLeads_UpdatesOnlyInactiveLeads()
        {
            var now = DateTime.UtcNow;

            var companyId = await _repository.Companies.Create(
                new Company
                {
                    Name = "Test Co",
                    Industry = CompanyIndustry.Tech,
                    CreatedAt = now,
                },
                CancellationToken.None
            );

            var contactId = await _repository.Contacts.Create(
                new Contact
                {
                    Name = "Test Contact",
                    Email = "test@test.com",
                    Phone = "123",
                    CompanyId = companyId,
                    CreatedBy = _employeeId,
                    CreatedAt = now,
                },
                CancellationToken.None
            );

            // 1. Old inactive lead (should become Lost)
            var oldLeadId = await _repository.Leads.Create(
                new Lead
                {
                    ContactId = contactId,
                    SalesRepId = _employeeId,
                    Status = LeadStatus.Contacted,
                    CreatedAt = now.AddDays(-30),
                },
                CancellationToken.None
            );

            var followUp1Id = await _repository.FollowUps.Create(
                new FollowUp { LeadId = oldLeadId, AssignedTo = _employeeId },
                CancellationToken.None
            );

            await _repository.FollowUps.MarkCompleted(
                followUp1Id,
                now.AddDays(-10),
                CancellationToken.None
            ); // older than cutoff (7 days)

            // 2. Active lead(should stay unchanged)
            var activeLeadId = await _repository.Leads.Create(
                new Lead
                {
                    ContactId = contactId,
                    SalesRepId = _employeeId,
                    Status = LeadStatus.Contacted,
                    CreatedAt = now.AddDays(-5),
                },
                CancellationToken.None
            );

            var followUp2Id = await _repository.FollowUps.Create(
                new FollowUp { LeadId = activeLeadId, AssignedTo = _employeeId },
                CancellationToken.None
            );

            await _repository.FollowUps.MarkCompleted(
                followUp2Id,
                now.AddDays(-1),
                CancellationToken.None
            ); // recent

            // 3. No followUps (should become Lost)
            var noActivityLeadId = await _repository.Leads.Create(
                new Lead
                {
                    ContactId = contactId,
                    SalesRepId = _employeeId,
                    Status = LeadStatus.Qualified,
                    CreatedAt = now.AddDays(-20),
                },
                CancellationToken.None
            );

            var handler = new ClearInactiveLeadsHandler(
                NullLogger<ClearInactiveLeadsHandler>.Instance,
                _repository
            );
            await handler.Handle(new ClearInactiveLeadsCommand(), CancellationToken.None);

            var oldLead = await _repository.Leads.GetById(oldLeadId, CancellationToken.None);
            var activeLead = await _repository.Leads.GetById(activeLeadId, CancellationToken.None);
            var noActivityLead = await _repository.Leads.GetById(
                noActivityLeadId,
                CancellationToken.None
            );

            Assert.Multiple(() =>
            {
                Assert.That(
                    oldLead!.Status,
                    Is.EqualTo(LeadStatus.Lost),
                    "Old inactive lead should be Lost"
                );
                Assert.That(
                    activeLead!.Status,
                    Is.Not.EqualTo(LeadStatus.Lost),
                    "Active lead should NOT be Lost"
                );
                Assert.That(
                    noActivityLead!.Status,
                    Is.EqualTo(LeadStatus.Lost),
                    "No-activity lead should be Lost"
                );
            });
        }

        [Test]
        public async Task GenerateActivityReportQuery_ReturnsCorrectActivities()
        {
            var now = DateTime.UtcNow;

            // Pitch
            var companyId = await _repository.Companies.Create(
                new Company
                {
                    Name = "Test Company",
                    Industry = CompanyIndustry.Tech,
                    CreatedAt = now.AddDays(-10),
                },
                CancellationToken.None
            );
            var contactId = await _repository.Contacts.Create(
                new Contact
                {
                    Name = "John Doe",
                    Email = "john@test.com",
                    Phone = "123456",
                    CompanyId = companyId,
                    CreatedBy = _employeeId,
                    CreatedAt = now.AddDays(-10),
                },
                CancellationToken.None
            );
            var leadId = await _repository.Leads.Create(
                new Lead
                {
                    ContactId = contactId,
                    SalesRepId = _employeeId,
                    Status = LeadStatus.Contacted,
                    CreatedAt = now.AddDays(-9),
                },
                CancellationToken.None
            );

            // FollowUps
            var followUp1 = await _repository.FollowUps.Create(
                new FollowUp { LeadId = leadId, AssignedTo = _employeeId },
                CancellationToken.None
            );

            await _repository.FollowUps.MarkCompleted(
                followUp1,
                now.AddDays(-7),
                CancellationToken.None
            );

            var followUp2 = await _repository.FollowUps.Create(
                new FollowUp
                {
                    LeadId = leadId,
                    AssignedTo = _employeeId,
                    CompletedAt = now.AddDays(-5),
                },
                CancellationToken.None
            );

            await _repository.FollowUps.MarkCompleted(
                followUp2,
                now.AddDays(-5),
                CancellationToken.None
            );

            // Close
            await _repository.Orders.Create(
                new Order
                {
                    LeadId = leadId,
                    SalesRepId = _employeeId,
                    TotalAmount = 1000,
                    CreatedAt = now.AddDays(-3),
                },
                CancellationToken.None
            );

            var activities = await _repository.Analytics.GetActivityReport(
                _employeeId,
                now.AddDays(-15),
                now,
                CancellationToken.None
            );

            Assert.That(activities, Is.Not.Null);
            Assert.That(activities, Has.Count.EqualTo(4));

            Assert.Multiple(() =>
            {
                Assert.That(activities.Any(a => a.ActivityType == "Pitch"), Is.True);

                Assert.That(activities.Count(a => a.ActivityType == "FollowUp"), Is.EqualTo(2));

                Assert.That(activities.Any(a => a.ActivityType == "Close"), Is.True);

                Assert.That(activities.All(a => a.LeadName == "John Doe"), Is.True);
                Assert.That(activities.All(a => a.LeadEmail == "john@test.com"), Is.True);

                Assert.That(activities.Select(r => r.DateTime), Is.Ordered);
            });
        }

        [Test]
        public async Task UpdateLeaderboard_PopulatesQuarterlyLeaderboardCorrectly()
        {
            var (start, _) = DateTimeHelpers.GetCurrentQuarter();

            // Employees
            var employee1 = await _repository.Employees.Create(
                new Employee
                {
                    Name = "Rep 1",
                    Email = "rep1@test.com",
                    PasswordHash = "x",
                    Role = EmployeeRole.SalesRep,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );

            var employee2 = await _repository.Employees.Create(
                new Employee
                {
                    Name = "Rep 2",
                    Email = "rep2@test.com",
                    PasswordHash = "x",
                    Role = EmployeeRole.SalesRep,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );

            // Leads
            var companyId = await _repository.Companies.Create(
                new Company
                {
                    Name = "Test Company",
                    Industry = CompanyIndustry.Tech,
                    CreatedAt = start.AddDays(10),
                },
                CancellationToken.None
            );

            var contact1 = await _repository.Contacts.Create(
                new Contact
                {
                    Name = "John Doe",
                    Email = "john.doe@test.com",
                    Phone = "123456",
                    CompanyId = companyId,
                    CreatedBy = employee1,
                    CreatedAt = start.AddDays(10),
                },
                CancellationToken.None
            );
            var lead1 = await _repository.Leads.Create(
                new Lead
                {
                    ContactId = contact1,
                    SalesRepId = employee1,
                    Status = LeadStatus.Contacted,
                    CreatedAt = start.AddDays(10),
                },
                CancellationToken.None
            );

            var contact2 = await _repository.Contacts.Create(
                new Contact
                {
                    Name = "John Wick",
                    Email = "john.wick@test.com",
                    Phone = "123456",
                    CompanyId = companyId,
                    CreatedBy = employee2,
                    CreatedAt = start.AddDays(11),
                },
                CancellationToken.None
            );
            var lead2 = await _repository.Leads.Create(
                new Lead
                {
                    ContactId = contact2,
                    SalesRepId = employee2,
                    Status = LeadStatus.Contacted,
                    CreatedAt = start.AddDays(11),
                },
                CancellationToken.None
            );

            var contact3 = await _repository.Contacts.Create(
                new Contact
                {
                    Name = "John Blaze",
                    Email = "john.blaze@test.com",
                    Phone = "123456",
                    CompanyId = companyId,
                    CreatedBy = employee2,
                    CreatedAt = start.AddDays(11),
                },
                CancellationToken.None
            );
            var lead3 = await _repository.Leads.Create(
                new Lead
                {
                    ContactId = contact3,
                    SalesRepId = employee2,
                    Status = LeadStatus.Contacted,
                    CreatedAt = start.AddDays(11),
                },
                CancellationToken.None
            );

            // Orders for employee 1
            await _repository.Orders.Create(
                new Order
                {
                    SalesRepId = employee1,
                    LeadId = lead1,
                    TotalAmount = 100,
                    CreatedAt = start.AddDays(35),
                },
                CancellationToken.None
            );

            // Orders for employee 2
            await _repository.Orders.Create(
                new Order
                {
                    SalesRepId = employee2,
                    LeadId = lead2,
                    TotalAmount = 300,
                    CreatedAt = start.AddDays(30),
                },
                CancellationToken.None
            );
            await _repository.Orders.Create(
                new Order
                {
                    SalesRepId = employee2,
                    LeadId = lead3,
                    TotalAmount = 200,
                    CreatedAt = start.AddDays(30),
                },
                CancellationToken.None
            );

            var handler = new UpdateLeaderboardHandler(
                NullLogger<UpdateLeaderboardHandler>.Instance,
                _repository
            );
            await handler.Handle(new UpdateLeaderboardCommand(), CancellationToken.None);

            var results = await _repository.Analytics.GetLeaderboardRows(
                start,
                CancellationToken.None
            );
            var rep1 = results.Single(r => r.EmployeeId == employee1);
            var rep2 = results.Single(r => r.EmployeeId == employee2);

            Assert.Multiple(() =>
            {
                Assert.That(results, Has.Count.EqualTo(2));
                Assert.That(rep1.Revenue, Is.EqualTo(100));
                Assert.That(rep2.Revenue, Is.EqualTo(500));
            });
        }

        [Test]
        public async Task ReassignEmployees_ReassignsAllEmployees_FromOneManagerToAnother()
        {
            var manager1Id = await _repository.Employees.Create(
                new Employee
                {
                    Name = "Manager 1",
                    Email = "m1@test.com",
                    PasswordHash = "x",
                    Role = EmployeeRole.SalesManager,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );
            var manager2Id = await _repository.Employees.Create(
                new Employee
                {
                    Name = "Manager 2",
                    Email = "m2@test.com",
                    PasswordHash = "x",
                    Role = EmployeeRole.SalesManager,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );
            var rep1 = await _repository.Employees.Create(
                new Employee
                {
                    Name = "Rep 1",
                    Email = "r1@test.com",
                    PasswordHash = "x",
                    Role = EmployeeRole.SalesRep,
                    ManagerId = manager1Id,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );
            var rep2 = await _repository.Employees.Create(
                new Employee
                {
                    Name = "Rep 2",
                    Email = "r2@test.com",
                    PasswordHash = "x",
                    Role = EmployeeRole.SalesRep,
                    ManagerId = manager1Id,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );

            var handler = new ReassignEmployeesHandler(
                NullLogger<ReassignEmployeesHandler>.Instance,
                new TestCurrentUser(999, EmployeeRole.Admin),
                _repository,
                Cache
            );
            await handler.Handle(
                new ReassignEmployeesCommand(manager1Id, manager2Id),
                CancellationToken.None
            );

            var reps = await _repository.Employees.GetByManagerId(
                manager2Id,
                1,
                50,
                CancellationToken.None
            );
            Assert.That(reps.Items.Select(r => r.Id), Is.EquivalentTo([rep1, rep2]));
        }

        [Test]
        public async Task ReassignEmployees_DoesNotMoveHistoricalManagerRevenueOrCommission()
        {
            var now = DateTime.UtcNow;
            var manager1Id = await _repository.Employees.Create(
                new Employee
                {
                    Name = "Original Manager",
                    Email = "original.manager@test.com",
                    PasswordHash = "x",
                    Role = EmployeeRole.SalesManager,
                    CreatedAt = now,
                },
                CancellationToken.None
            );
            var manager2Id = await _repository.Employees.Create(
                new Employee
                {
                    Name = "New Manager",
                    Email = "new.manager@test.com",
                    PasswordHash = "x",
                    Role = EmployeeRole.SalesManager,
                    CreatedAt = now,
                },
                CancellationToken.None
            );
            var repId = await _repository.Employees.Create(
                new Employee
                {
                    Name = "Rep",
                    Email = "historical.rep@test.com",
                    PasswordHash = "x",
                    Role = EmployeeRole.SalesRep,
                    ManagerId = manager1Id,
                    CreatedAt = now,
                },
                CancellationToken.None
            );
            var companyId = await _repository.Companies.Create(
                new Company
                {
                    Name = "Historical Revenue Co",
                    Industry = CompanyIndustry.Tech,
                    CreatedAt = now,
                },
                CancellationToken.None
            );
            var contactId = await _repository.Contacts.Create(
                new Contact
                {
                    Name = "Historical Buyer",
                    Email = "buyer@test.com",
                    Phone = "123",
                    CompanyId = companyId,
                    CreatedBy = repId,
                    CreatedAt = now,
                },
                CancellationToken.None
            );
            var leadId = await _repository.Leads.Create(
                new Lead
                {
                    ContactId = contactId,
                    SalesRepId = repId,
                    Status = LeadStatus.Won,
                    CreatedAt = now,
                },
                CancellationToken.None
            );

            await _repository.Orders.Create(
                new Order
                {
                    LeadId = leadId,
                    SalesRepId = repId,
                    OverseenByManagerId = manager1Id,
                    TotalAmount = 10_000m,
                    CreatedAt = now,
                },
                CancellationToken.None
            );

            var reassignHandler = new ReassignEmployeesHandler(
                NullLogger<ReassignEmployeesHandler>.Instance,
                new TestCurrentUser(999, EmployeeRole.Admin),
                _repository,
                Cache
            );
            await reassignHandler.Handle(
                new ReassignEmployeesCommand(manager1Id, manager2Id),
                CancellationToken.None
            );

            var start = new DateTime(now.Year, now.Month, 1);
            var end = start.AddMonths(1);
            var originalManagerRevenue = await _repository.Analytics.GetRevenueBySalesManager(
                start,
                end,
                CancellationToken.None,
                manager1Id
            );
            var newManagerRevenue = await _repository.Analytics.GetRevenueBySalesManager(
                start,
                end,
                CancellationToken.None,
                manager2Id
            );
            var commissionHandler = new GetCommissionPreviewHandler(
                NullLogger<GetCommissionPreviewHandler>.Instance,
                new TestCurrentUser(999, EmployeeRole.Admin),
                _repository
            );
            var originalManagerCommission = await commissionHandler.Handle(
                new SalesPlatform.Application.Analytics.Queries.GetCommissionPreviewQuery(
                    manager1Id
                ),
                CancellationToken.None
            );
            var newManagerCommission = await commissionHandler.Handle(
                new SalesPlatform.Application.Analytics.Queries.GetCommissionPreviewQuery(
                    manager2Id
                ),
                CancellationToken.None
            );

            Assert.Multiple(() =>
            {
                Assert.That(originalManagerRevenue.Single().Revenue, Is.EqualTo(10_000m));
                Assert.That(newManagerRevenue, Is.Empty);
                Assert.That(originalManagerCommission.TotalRevenue, Is.EqualTo(10_000m));
                Assert.That(originalManagerCommission.Commission, Is.GreaterThan(0m));
                Assert.That(newManagerCommission.TotalRevenue, Is.EqualTo(0m));
                Assert.That(newManagerCommission.Commission, Is.EqualTo(0m));
            });
        }

        [Test]
        public async Task ReassignEmployees_FromNonManager_Throws()
        {
            var nonManagerId = await _repository.Employees.Create(
                new Employee
                {
                    Name = "Rep",
                    Email = "salesrep@test.com",
                    PasswordHash = "x",
                    Role = EmployeeRole.SalesRep,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );
            var managerId = await _repository.Employees.Create(
                new Employee
                {
                    Name = "Manager",
                    Email = "m@test.com",
                    PasswordHash = "x",
                    Role = EmployeeRole.SalesManager,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );

            var handler = new ReassignEmployeesHandler(
                NullLogger<ReassignEmployeesHandler>.Instance,
                new TestCurrentUser(999, EmployeeRole.Admin),
                _repository,
                Cache
            );

            Assert.ThrowsAsync<InvalidOperationException>(() =>
                handler.Handle(
                    new ReassignEmployeesCommand(nonManagerId, managerId),
                    CancellationToken.None
                )
            );
        }

        [Test]
        public async Task ReassignEmployees_ToNonManager_Throws()
        {
            var managerId = await _repository.Employees.Create(
                new Employee
                {
                    Name = "Manager",
                    Email = "m@test.com",
                    PasswordHash = "x",
                    Role = EmployeeRole.SalesManager,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );
            var nonManagerId = await _repository.Employees.Create(
                new Employee
                {
                    Name = "Rep",
                    Email = "salesrep@test.com",
                    PasswordHash = "x",
                    Role = EmployeeRole.SalesRep,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );

            var handler = new ReassignEmployeesHandler(
                NullLogger<ReassignEmployeesHandler>.Instance,
                new TestCurrentUser(999, EmployeeRole.Admin),
                _repository,
                Cache
            );

            Assert.ThrowsAsync<InvalidOperationException>(() =>
                handler.Handle(
                    new ReassignEmployeesCommand(managerId, nonManagerId),
                    CancellationToken.None
                )
            );
        }

        private sealed class TestCurrentUser(long employeeId, EmployeeRole role) : ICurrentUser
        {
            public long EmployeeId { get; } = employeeId;

            public EmployeeRole Role { get; } = role;
        }
    }
}
