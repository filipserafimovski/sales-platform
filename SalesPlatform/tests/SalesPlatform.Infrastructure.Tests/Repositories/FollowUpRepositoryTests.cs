using SalesPlatform.Domain.Enums;
using SalesPlatform.Domain.Entities;
using SalesPlatform.Infrastructure.Data;
using SalesPlatform.Infrastructure.Data.Repositories;

namespace SalesPlatform.Infrastructure.Tests.Repositories
{
    [TestFixture]
    [NonParallelizable]
    public class FollowUpsRepositoryTests
    {
        protected DbConnectionFactory Factory = null!;
        protected FollowUpRepository FollowUpRepo = null!;
        protected CompanyRepository CompanyRepo = null!;
        protected EmployeeRepository EmployeeRepo = null!;
        protected ContactRepository ContactRepo = null!;
        protected LeadRepository LeadRepo = null!;

        private long _companyId;
        private long _employeeId;
        private long _leadId;

        [SetUp]
        public async Task SetUp()
        {
            Factory = new DbConnectionFactory("SALESPLATFORM_TEST_DB_CONNECTION");

            FollowUpRepo = new FollowUpRepository(Factory);
            CompanyRepo = new CompanyRepository(Factory);
            EmployeeRepo = new EmployeeRepository(Factory);
            ContactRepo = new ContactRepository(Factory);
            LeadRepo = new LeadRepository(Factory);

            _companyId = await CompanyRepo.Create(new Company
            {
                Name = "TestCo",
                Industry = Domain.Enums.CompanyIndustry.Tech,
                CreatedAt = DateTime.UtcNow
            });

            _employeeId = await EmployeeRepo.Create(new Employee
            {
                Name = "John Doe",
                Email = "john.doe@test.com",
                Role = EmployeeRole.SalesRep,
                CreatedAt = DateTime.UtcNow
            });

            var contactId = await ContactRepo.Create(new Contact
            {
                CompanyId = _companyId,
                Name = "Contact Person",
                Email = "contact@test.com",
                CreatedBy = _employeeId,
                CreatedAt = DateTime.UtcNow
            });

            _leadId = await LeadRepo.Create(new Lead
            {
                ContactId = contactId,
                SalesRepId = _employeeId,
                Status = LeadStatus.Contacted,
                CreatedAt = DateTime.UtcNow
            });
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

            await using var cmd = await Factory.CreateCommand(sql);
            await cmd.ExecuteNonQueryAsync();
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
                CreatedAt = DateTime.UtcNow
            };

            var id = await FollowUpRepo.Create(followUp);
            var fetched = await FollowUpRepo.GetById(id);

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
            var pendingId = await FollowUpRepo.Create(new FollowUp
            {
                LeadId = _leadId,
                AssignedTo = _employeeId,
                DueAt = DateTime.UtcNow.AddDays(1),
                Notes = null,
                CompletedAt = null,
                CreatedAt = DateTime.UtcNow
            });

            var completedId = await FollowUpRepo.Create(new FollowUp
            {
                LeadId = _leadId,
                AssignedTo = _employeeId,
                DueAt = DateTime.UtcNow.AddDays(1),
                Notes = null,
                CreatedAt = DateTime.UtcNow
            });
            await FollowUpRepo.MarkCompleted(completedId, DateTime.UtcNow);

            var pendingList = await FollowUpRepo.GetPendingByAssignedTo(_employeeId);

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
            var id = await FollowUpRepo.Create(new FollowUp
            {
                LeadId = _leadId,
                AssignedTo = _employeeId,
                DueAt = DateTime.UtcNow.AddDays(1),
                Notes = "Initial",
                CompletedAt = null,
                CreatedAt = DateTime.UtcNow
            });

            var followUp = await FollowUpRepo.GetById(id);
            followUp!.DueAt = followUp.DueAt.AddDays(2);
            followUp.Notes = "Postponed";

            await FollowUpRepo.Update(followUp);

            var updated = await FollowUpRepo.GetById(id);
            Assert.Multiple(() =>
            {
                Assert.That(updated!.DueAt, Is.EqualTo(followUp.DueAt));
                Assert.That(updated.Notes, Is.EqualTo("Postponed"));
            });
        }

        [Test]
        public async Task MarkCompleted_Works()
        {
            var id = await FollowUpRepo.Create(new FollowUp
            {
                LeadId = _leadId,
                AssignedTo = _employeeId,
                DueAt = DateTime.UtcNow.AddDays(1),
                Notes = null,
                CompletedAt = null,
                CreatedAt = DateTime.UtcNow
            });

            var completedAt = DateTime.UtcNow;
            await FollowUpRepo.MarkCompleted(id, completedAt);

            var fetched = await FollowUpRepo.GetById(id);
            Assert.That(
                fetched!.CompletedAt,
                Is.EqualTo(completedAt).Within(TimeSpan.FromSeconds(1)) // Revisit later
            );
        }

        [Test]
        public async Task Delete_Works()
        {
            var id = await FollowUpRepo.Create(new FollowUp
            {
                LeadId = _leadId,
                AssignedTo = _employeeId,
                DueAt = DateTime.UtcNow.AddDays(1),
                Notes = null,
                CompletedAt = null,
                CreatedAt = DateTime.UtcNow
            });

            await FollowUpRepo.Delete(id);
            var fetched = await FollowUpRepo.GetById(id);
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
                CreatedAt = DateTime.UtcNow
            };
            var followUp2 = new FollowUp
            {
                LeadId = _leadId,
                AssignedTo = _employeeId,
                DueAt = DateTime.UtcNow.AddDays(2),
                Notes = "Second call",
                CompletedAt = null,
                CreatedAt = DateTime.UtcNow
            };

            var id1 = await FollowUpRepo.Create(followUp1);
            var id2 = await FollowUpRepo.Create(followUp2);

            var list = await FollowUpRepo.GetByLeadId(_leadId);

            Assert.Multiple(() =>
            {
                Assert.That(list, Has.Count.EqualTo(2));
                Assert.That(list.Any(f => f.Id == id1));
                Assert.That(list.Any(f => f.Id == id2));
                Assert.That(list.All(f => f.LeadId == _leadId));
            });
        }

    }
}
