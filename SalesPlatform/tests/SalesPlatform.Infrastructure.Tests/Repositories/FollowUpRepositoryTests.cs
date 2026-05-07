using SalesPlatform.Domain.Entities;
using SalesPlatform.Domain.Enums;
using SalesPlatform.Infrastructure.Data;
using SalesPlatform.Infrastructure.Data.Repositories;

namespace SalesPlatform.Infrastructure.Tests.Repositories
{
    [TestFixture]
    [NonParallelizable]
    public class FollowUpsRepositoryTests
    {
        private DbConnectionFactory _factory = null!;
        private UnitOfWork _unitOfWork = null!;

        private Repository _repository = null!;

        private long _companyId;
        private long _employeeId;
        private long _leadId;

        [SetUp]
        public async Task SetUp()
        {
            _factory = new DbConnectionFactory("SALESPLATFORM_TEST_DB_CONNECTION");
            _unitOfWork = await UnitOfWork.CreateAsync(_factory);

            _repository = new Repository(_unitOfWork, _factory);

            _companyId = await _repository.Companies.Create(
                new Company
                {
                    Name = "TestCo",
                    Industry = CompanyIndustry.Tech,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );

            _employeeId = await _repository.Employees.Create(
                new Employee
                {
                    Name = "John Doe",
                    Email = "john.doe@test.com",
                    PasswordHash = string.Empty,
                    Role = EmployeeRole.SalesRep,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );

            var contactId = await _repository.Contacts.Create(
                new Contact
                {
                    CompanyId = _companyId,
                    Name = "Contact Person",
                    Email = "contact@test.com",
                    CreatedBy = _employeeId,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );

            _leadId = await _repository.Leads.Create(
                new Lead
                {
                    ContactId = contactId,
                    SalesRepId = _employeeId,
                    Status = LeadStatus.Contacted,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );
        }

        [TearDown]
        public async Task TearDown()
        {
            var sql = $"""
                SET FOREIGN_KEY_CHECKS=0;
                TRUNCATE TABLE sales_FollowUps;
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
            var followUp = new FollowUp
            {
                LeadId = _leadId,
                AssignedTo = _employeeId,
                DueAt = DateTime.UtcNow.AddDays(1),
                Notes = "Call about proposal",
                CompletedAt = null,
                CreatedAt = DateTime.UtcNow,
            };

            var id = await _repository.FollowUps.Create(followUp, CancellationToken.None);
            var fetched = await _repository.FollowUps.GetById(id, CancellationToken.None);

            Assert.Multiple(() =>
            {
                Assert.That(fetched, Is.Not.Null);
                Assert.That(fetched!.LeadId, Is.EqualTo(_leadId));
                Assert.That(fetched.AssignedTo, Is.EqualTo(_employeeId));
                Assert.That(fetched.CompletedAt, Is.Null);
                Assert.That(fetched.Notes, Is.EqualTo("Call about proposal"));
            });
        }

        [Test]
        public async Task GetPendingByAssignedTo_ReturnsOnlyPending()
        {
            var pendingId = await _repository.FollowUps.Create(
                new FollowUp
                {
                    LeadId = _leadId,
                    AssignedTo = _employeeId,
                    DueAt = DateTime.UtcNow.AddDays(1),
                    Notes = null,
                    CompletedAt = null,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );

            var completedId = await _repository.FollowUps.Create(
                new FollowUp
                {
                    LeadId = _leadId,
                    AssignedTo = _employeeId,
                    DueAt = DateTime.UtcNow.AddDays(1),
                    Notes = null,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );
            await _repository.FollowUps.MarkCompleted(
                completedId,
                DateTime.UtcNow,
                CancellationToken.None
            );

            var pendingList = await _repository.FollowUps.GetPendingByAssignedTo(
                _employeeId,
                1,
                50,
                null,
                null,
                CancellationToken.None
            );

            Assert.Multiple(() =>
            {
                Assert.That(pendingList.Items.Any(f => f.Id == pendingId));
                Assert.That(pendingList.Items.All(f => f.CompletedAt == null));
                Assert.That(pendingList.Items.All(f => f.Id != completedId));
            });
        }

        [Test]
        public async Task GetPendingByAssignedTo_ExcludeDueToday_ExcludesTodayRows()
        {
            var todayId = await _repository.FollowUps.Create(
                new FollowUp
                {
                    LeadId = _leadId,
                    AssignedTo = _employeeId,
                    DueAt = DateTime.UtcNow.Date.AddHours(10),
                    Notes = "Today",
                    CompletedAt = null,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );

            var laterId = await _repository.FollowUps.Create(
                new FollowUp
                {
                    LeadId = _leadId,
                    AssignedTo = _employeeId,
                    DueAt = DateTime.UtcNow.Date.AddDays(1).AddHours(10),
                    Notes = "Tomorrow",
                    CompletedAt = null,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );

            var result = await _repository.FollowUps.GetPendingByAssignedTo(
                _employeeId,
                1,
                50,
                DateTime.UtcNow.Date,
                DateTime.UtcNow.Date.AddDays(1),
                CancellationToken.None
            );

            Assert.Multiple(() =>
            {
                Assert.That(result.Items.Any(f => f.Id == todayId), Is.False);
                Assert.That(result.Items.Any(f => f.Id == laterId), Is.True);
            });
        }

        [Test]
        public async Task Update_AllowsPostponingAndNotes()
        {
            var id = await _repository.FollowUps.Create(
                new FollowUp
                {
                    LeadId = _leadId,
                    AssignedTo = _employeeId,
                    DueAt = DateTime.UtcNow.AddDays(1),
                    Notes = "Initial",
                    CompletedAt = null,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );

            var followUp = await _repository.FollowUps.GetById(id, CancellationToken.None);

            var updatedFollowUp = new FollowUp()
            {
                Id = id,
                DueAt = followUp!.DueAt.AddDays(2),
                Notes = "Postponed",
            };
            await _repository.FollowUps.Update(updatedFollowUp, CancellationToken.None);

            var updated = await _repository.FollowUps.GetById(id, CancellationToken.None);
            Assert.Multiple(() =>
            {
                Assert.That(updated!.DueAt, Is.EqualTo(followUp.DueAt.AddDays(2)));
                Assert.That(updated.Notes, Is.EqualTo("Postponed"));
            });
        }

        [Test]
        public async Task MarkCompleted_Works()
        {
            var id = await _repository.FollowUps.Create(
                new FollowUp
                {
                    LeadId = _leadId,
                    AssignedTo = _employeeId,
                    DueAt = DateTime.UtcNow.AddDays(1),
                    Notes = null,
                    CompletedAt = null,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );

            var completedAt = DateTime.UtcNow;
            await _repository.FollowUps.MarkCompleted(id, completedAt, CancellationToken.None);

            var fetched = await _repository.FollowUps.GetById(id, CancellationToken.None);
            Assert.That(
                fetched!.CompletedAt,
                Is.EqualTo(completedAt).Within(TimeSpan.FromSeconds(1)) // Revisit later
            );
        }

        [Test]
        public async Task SoftDelete_Works()
        {
            var id = await _repository.FollowUps.Create(
                new FollowUp
                {
                    LeadId = _leadId,
                    AssignedTo = _employeeId,
                    DueAt = DateTime.UtcNow.AddDays(1),
                    Notes = null,
                    CompletedAt = null,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );

            await _repository.FollowUps.SoftDelete(id, CancellationToken.None);
            var fetched = await _repository.FollowUps.GetById(id, CancellationToken.None);
            Assert.That(fetched, Is.Null);
        }

        [Test]
        public async Task GetByLeadId_ReturnsAllFollowUpsForLead()
        {
            var followUp1 = new FollowUp
            {
                LeadId = _leadId,
                AssignedTo = _employeeId,
                DueAt = DateTime.UtcNow.AddDays(1),
                Notes = "First call",
                CompletedAt = null,
                CreatedAt = DateTime.UtcNow,
            };
            var followUp2 = new FollowUp
            {
                LeadId = _leadId,
                AssignedTo = _employeeId,
                DueAt = DateTime.UtcNow.AddDays(2),
                Notes = "Second call",
                CompletedAt = null,
                CreatedAt = DateTime.UtcNow,
            };

            var id1 = await _repository.FollowUps.Create(followUp1, CancellationToken.None);
            var id2 = await _repository.FollowUps.Create(followUp2, CancellationToken.None);

            var list = await _repository.FollowUps.GetByLeadId(
                _leadId,
                1,
                50,
                CancellationToken.None
            );

            Assert.Multiple(() =>
            {
                Assert.That(list.Items, Has.Count.EqualTo(2));
                Assert.That(list.TotalCount, Is.EqualTo(2));
                Assert.That(list.Items.Any(f => f.Id == id1));
                Assert.That(list.Items.Any(f => f.Id == id2));
                Assert.That(list.Items.All(f => f.ContactName == "Contact Person"));
            });
        }

        [Test]
        public async Task GetDueToday_ReturnsCorrectFollowUps()
        {
            var now = new DateTime(2026, 3, 19, 15, 7, 41);
            var beginningOfToday = now.Date;
            var beginningOfTomorrow = beginningOfToday.AddDays(1);

            var dueTodayFollowUpId = await _repository.FollowUps.Create(
                new FollowUp
                {
                    LeadId = _leadId,
                    AssignedTo = _employeeId,
                    DueAt = now.AddHours(2),
                    Notes = "Call client today",
                    CompletedAt = null,
                    CreatedAt = now,
                },
                CancellationToken.None
            );

            await _repository.FollowUps.Create(
                new FollowUp
                {
                    LeadId = _leadId,
                    AssignedTo = _employeeId,
                    DueAt = now.AddDays(1),
                    Notes = "Call client tomorrow",
                    CompletedAt = null,
                    CreatedAt = now,
                },
                CancellationToken.None
            );

            var dueToday = await _repository.FollowUps.GetDueBetween(
                _employeeId,
                beginningOfToday,
                beginningOfTomorrow,
                1,
                50,
                CancellationToken.None
            );
            Assert.Multiple(() =>
            {
                Assert.That(
                    dueToday.Items,
                    Has.Count.EqualTo(1),
                    "Only one follow-up should be due today"
                );
                var todayFollowUp = dueToday.Items[0];
                Assert.That(todayFollowUp.Id, Is.EqualTo(dueTodayFollowUpId));
                Assert.That(todayFollowUp.ContactName, Is.EqualTo("Contact Person"));
                Assert.That(todayFollowUp.CompanyName, Is.Not.Empty);
            });
        }
    }
}
