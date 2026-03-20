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

        private FollowUpRepository _followUpRepo = null!;
        private CompanyRepository _companyRepo = null!;
        private EmployeeRepository _employeeRepo = null!;
        private ContactRepository _contactRepo = null!;
        private LeadRepository _leadRepo = null!;

        private long _companyId;
        private long _employeeId;
        private long _leadId;

        [SetUp]
        public async Task SetUp()
        {
            _factory = new DbConnectionFactory("SALESPLATFORM_TEST_DB_CONNECTION");
            _unitOfWork = await UnitOfWork.CreateAsync(_factory);

            _followUpRepo = new FollowUpRepository(_unitOfWork);
            _companyRepo = new CompanyRepository(_unitOfWork);
            _employeeRepo = new EmployeeRepository(_unitOfWork);
            _contactRepo = new ContactRepository(_unitOfWork);
            _leadRepo = new LeadRepository(_unitOfWork);

            _companyId = await _companyRepo.Create(
                new Company
                {
                    Name = "TestCo",
                    Industry = CompanyIndustry.Tech,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );

            _employeeId = await _employeeRepo.Create(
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

            var contactId = await _contactRepo.Create(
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

            _leadId = await _leadRepo.Create(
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

            var id = await _followUpRepo.Create(followUp, CancellationToken.None);
            var fetched = await _followUpRepo.GetById(id, CancellationToken.None);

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
            var pendingId = await _followUpRepo.Create(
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

            var completedId = await _followUpRepo.Create(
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
            await _followUpRepo.MarkCompleted(completedId, DateTime.UtcNow, CancellationToken.None);

            var pendingList = await _followUpRepo.GetPendingByAssignedTo(
                _employeeId,
                CancellationToken.None
            );

            Assert.Multiple(() =>
            {
                Assert.That(pendingList.Any(f => f.Id == pendingId));
                Assert.That(pendingList.All(f => f.CompletedAt == null));
                Assert.That(pendingList.All(f => f.Id != completedId));
            });
        }

        [Test]
        public async Task Update_AllowsPostponingAndNotes()
        {
            var id = await _followUpRepo.Create(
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

            var followUp = await _followUpRepo.GetById(id, CancellationToken.None);

            var updatedFollowUp = new FollowUp()
            {
                Id = id,
                DueAt = followUp!.DueAt.AddDays(2),
                Notes = "Postponed",
            };
            await _followUpRepo.Update(updatedFollowUp, CancellationToken.None);

            var updated = await _followUpRepo.GetById(id, CancellationToken.None);
            Assert.Multiple(() =>
            {
                Assert.That(updated!.DueAt, Is.EqualTo(followUp.DueAt.AddDays(2)));
                Assert.That(updated.Notes, Is.EqualTo("Postponed"));
            });
        }

        [Test]
        public async Task MarkCompleted_Works()
        {
            var id = await _followUpRepo.Create(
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
            await _followUpRepo.MarkCompleted(id, completedAt, CancellationToken.None);

            var fetched = await _followUpRepo.GetById(id, CancellationToken.None);
            Assert.That(
                fetched!.CompletedAt,
                Is.EqualTo(completedAt).Within(TimeSpan.FromSeconds(1)) // Revisit later
            );
        }

        [Test]
        public async Task Delete_Works()
        {
            var id = await _followUpRepo.Create(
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

            await _followUpRepo.Delete(id, CancellationToken.None);
            var fetched = await _followUpRepo.GetById(id, CancellationToken.None);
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

            var id1 = await _followUpRepo.Create(followUp1, CancellationToken.None);
            var id2 = await _followUpRepo.Create(followUp2, CancellationToken.None);

            var list = await _followUpRepo.GetByLeadId(_leadId, CancellationToken.None);

            Assert.Multiple(() =>
            {
                Assert.That(list, Has.Count.EqualTo(2));
                Assert.That(list.Any(f => f.Id == id1));
                Assert.That(list.Any(f => f.Id == id2));
                Assert.That(list.All(f => f.ContactName == "Contact Person"));
            });
        }

        [Test]
        public async Task GetDueToday_ReturnsCorrectFollowUps()
        {
            var now = new DateTime(2026, 3, 19, 15, 7, 41);
            var beginningOfToday = now.Date;
            var beginningOfTomorrow = beginningOfToday.AddDays(1);

            var dueTodayFollowUpId = await _followUpRepo.Create(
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

            await _followUpRepo.Create(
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

            var dueToday = await _followUpRepo.GetDueBetween(
                _employeeId,
                beginningOfToday,
                beginningOfTomorrow,
                CancellationToken.None
            );
            Assert.Multiple(() =>
            {
                Assert.That(
                    dueToday,
                    Has.Count.EqualTo(1),
                    "Only one follow-up should be due today"
                );
                var todayFollowUp = dueToday[0];
                Assert.That(todayFollowUp.Id, Is.EqualTo(dueTodayFollowUpId));
                Assert.That(todayFollowUp.ContactName, Is.EqualTo("Contact Person"));
                Assert.That(todayFollowUp.CompanyName, Is.Not.Empty);
            });
        }
    }
}
