using SalesPlatform.Domain.Entities;
using SalesPlatform.Domain.Enums;
using SalesPlatform.Infrastructure.Data;
using SalesPlatform.Infrastructure.Data.Repositories;

namespace SalesPlatform.Infrastructure.Tests.Repositories
{
    [TestFixture]
    [NonParallelizable]
    public class LeadRepositoryTests
    {
        private DbConnectionFactory _factory = null!;
        private UnitOfWork _unitOfWork = null!;

        private Repository _repository = null!;

        private long _employeeId;
        private long _companyId;
        private long _contactId;

        [SetUp]
        public async Task SetUp()
        {
            _factory = new DbConnectionFactory("SALESPLATFORM_TEST_DB_CONNECTION");
            _unitOfWork = await UnitOfWork.CreateAsync(_factory);

            _repository = new Repository(_unitOfWork, _factory);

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

            _companyId = await _repository.Companies.Create(
                new Company
                {
                    Name = "Test Company",
                    Industry = CompanyIndustry.Tech,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );

            _contactId = await _repository.Contacts.Create(
                new Contact
                {
                    Name = "Contact Test",
                    Email = "contact@test.com",
                    Phone = "123456",
                    CompanyId = _companyId,
                    CreatedBy = _employeeId,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );
        }

        [TearDown]
        public async Task TearDown()
        {
            // FK-safe teardown: Leads > Contacts > Companies > Employees
            var sql = $"""
                SET FOREIGN_KEY_CHECKS=0;
                TRUNCATE TABLE sales_FollowUps;
                TRUNCATE TABLE sales_Leads;
                TRUNCATE TABLE sales_Contacts;
                TRUNCATE TABLE operations_Companies;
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
            var lead = new Lead
            {
                ContactId = _contactId,
                SalesRepId = _employeeId,
                Status = LeadStatus.Contacted,
                CreatedAt = DateTime.UtcNow,
            };

            var id = await _repository.Leads.Create(lead, CancellationToken.None);
            var fetched = await _repository.Leads.GetById(id, CancellationToken.None);

            Assert.Multiple(() =>
            {
                Assert.That(fetched, Is.Not.Null);
                Assert.That(fetched!.ContactId, Is.EqualTo(_contactId));
                Assert.That(fetched.SalesRepId, Is.EqualTo(_employeeId));
                Assert.That(fetched.Status, Is.EqualTo(LeadStatus.Contacted));
            });
        }

        [Test]
        public async Task GetByContactId_ReturnsLeads()
        {
            await _repository.Leads.Create(
                new Lead
                {
                    ContactId = _contactId,
                    SalesRepId = _employeeId,
                    Status = LeadStatus.Contacted,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );

            var leads = await _repository.Leads.GetByContactId(
                _contactId,
                1,
                50,
                CancellationToken.None
            );

            Assert.Multiple(() =>
            {
                Assert.That(leads.Items, Has.Count.EqualTo(1));
                Assert.That(leads.TotalCount, Is.EqualTo(1));
                Assert.That(leads.Items[0].ContactEmail, Is.EqualTo("contact@test.com"));
            });
        }

        [Test]
        public async Task GetContactLeadHistory_ReturnsPursuitPeriodAndWonFlag()
        {
            var leadId = await _repository.Leads.Create(
                new Lead
                {
                    ContactId = _contactId,
                    SalesRepId = _employeeId,
                    Status = LeadStatus.Won,
                    CreatedAt = DateTime.UtcNow.AddDays(-5),
                },
                CancellationToken.None
            );
            var completedAt = DateTime.UtcNow.AddDays(-1);

            await _repository.FollowUps.Create(
                new FollowUp
                {
                    LeadId = leadId,
                    AssignedTo = _employeeId,
                    DueAt = DateTime.UtcNow.AddDays(-2),
                    CompletedAt = DateTime.UtcNow.AddDays(-3),
                    CreatedAt = DateTime.UtcNow.AddDays(-4),
                },
                CancellationToken.None
            );
            await _repository.FollowUps.Create(
                new FollowUp
                {
                    LeadId = leadId,
                    AssignedTo = _employeeId,
                    DueAt = completedAt,
                    CompletedAt = completedAt,
                    CreatedAt = DateTime.UtcNow.AddDays(-2),
                },
                CancellationToken.None
            );

            var result = await _repository.Leads.GetContactLeadHistory(
                _contactId,
                1,
                10,
                CancellationToken.None
            );

            Assert.Multiple(() =>
            {
                Assert.That(result.Items, Has.Count.EqualTo(1));
                Assert.That(result.TotalCount, Is.EqualTo(1));
                Assert.That(result.Items[0].LeadId, Is.EqualTo(leadId));
                Assert.That(result.Items[0].SalesRepId, Is.EqualTo(_employeeId));
                Assert.That(result.Items[0].SalesRepName, Is.EqualTo("SalesRep Test"));
                Assert.That(
                    result.Items[0].LastCompletedFollowUpAt,
                    Is.EqualTo(completedAt).Within(TimeSpan.FromSeconds(1))
                );
                Assert.That(result.Items[0].IsWon, Is.True);
            });
        }

        [Test]
        public async Task GetIdsByContactId_ReturnsOnlyActiveLeadIds()
        {
            var activeLeadId = await _repository.Leads.Create(
                new Lead
                {
                    ContactId = _contactId,
                    SalesRepId = _employeeId,
                    Status = LeadStatus.Contacted,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );
            var deletedLeadId = await _repository.Leads.Create(
                new Lead
                {
                    ContactId = _contactId,
                    SalesRepId = _employeeId,
                    Status = LeadStatus.Qualified,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );
            await _repository.Leads.SoftDelete(deletedLeadId, CancellationToken.None);

            var leadIds = await _repository.Leads.GetIdsByContactId(
                _contactId,
                CancellationToken.None
            );

            Assert.That(leadIds, Is.EqualTo(new[] { activeLeadId }));
        }

        [Test]
        public async Task GetIdsByContactId_WithIncludeSoftDeleted_ReturnsAllLeadIds()
        {
            var activeLeadId = await _repository.Leads.Create(
                new Lead
                {
                    ContactId = _contactId,
                    SalesRepId = _employeeId,
                    Status = LeadStatus.Contacted,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );
            var deletedLeadId = await _repository.Leads.Create(
                new Lead
                {
                    ContactId = _contactId,
                    SalesRepId = _employeeId,
                    Status = LeadStatus.Qualified,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );
            await _repository.Leads.SoftDelete(deletedLeadId, CancellationToken.None);

            var leadIds = await _repository.Leads.GetIdsByContactId(
                _contactId,
                CancellationToken.None,
                includeSoftDeleted: true
            );

            Assert.That(leadIds, Is.EqualTo(new[] { activeLeadId, deletedLeadId }));
        }

        [Test]
        public async Task GetAll_WithDeletedOnly_ReturnsSoftDeletedLeadsOnly()
        {
            await _repository.Leads.Create(
                new Lead
                {
                    ContactId = _contactId,
                    SalesRepId = _employeeId,
                    Status = LeadStatus.Contacted,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );
            var deletedLeadId = await _repository.Leads.Create(
                new Lead
                {
                    ContactId = _contactId,
                    SalesRepId = _employeeId,
                    Status = LeadStatus.Qualified,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );
            await _repository.Leads.SoftDelete(deletedLeadId, CancellationToken.None);

            var deletedLeads = await _repository.Leads.GetAll(
                1,
                50,
                "Contact",
                CancellationToken.None,
                deletedOnly: true
            );

            Assert.Multiple(() =>
            {
                Assert.That(deletedLeads.Items, Has.Count.EqualTo(1));
                Assert.That(deletedLeads.TotalCount, Is.EqualTo(1));
                Assert.That(deletedLeads.Items[0].Id, Is.EqualTo(deletedLeadId));
            });
        }

        [Test]
        public async Task GetBySalesRepId_ReturnsLeads()
        {
            await _repository.Leads.Create(
                new Lead
                {
                    ContactId = _contactId,
                    SalesRepId = _employeeId,
                    Status = LeadStatus.Contacted,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );

            var leads = await _repository.Leads.GetBySalesRepId(
                _employeeId,
                1,
                50,
                null,
                CancellationToken.None
            );

            Assert.Multiple(() =>
            {
                Assert.That(leads.Items, Has.Count.EqualTo(1));
                Assert.That(leads.TotalCount, Is.EqualTo(1));
                Assert.That(leads.Items[0].SalesRepName, Is.EqualTo("SalesRep Test"));
            });
        }

        [Test]
        public async Task UpdateStatus_Works()
        {
            var id = await _repository.Leads.Create(
                new Lead
                {
                    ContactId = _contactId,
                    SalesRepId = _employeeId,
                    Status = LeadStatus.Contacted,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );

            await _repository.Leads.UpdateStatus(id, LeadStatus.Contacted, CancellationToken.None);
            var lead = await _repository.Leads.GetById(id, CancellationToken.None);

            Assert.That(lead!.Status, Is.EqualTo(LeadStatus.Contacted));
        }

        [Test]
        public async Task SoftDelete_WorksAndPreservesContactAndEmployeeRecords()
        {
            var id = await _repository.Leads.Create(
                new Lead
                {
                    ContactId = _contactId,
                    SalesRepId = _employeeId,
                    Status = LeadStatus.Contacted,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );

            await _repository.Leads.SoftDelete(id, CancellationToken.None);

            var fetchedLead = await _repository.Leads.GetById(id, CancellationToken.None);
            var fetchedContact = await _repository.Contacts.GetById(
                _contactId,
                CancellationToken.None
            );
            var fetchedEmployee = await _repository.Employees.GetById(
                _employeeId,
                CancellationToken.None
            );

            Assert.Multiple(() =>
            {
                Assert.That(fetchedLead, Is.Null);
                Assert.That(fetchedContact, Is.Not.Null);
                Assert.That(fetchedEmployee, Is.Not.Null);
            });
        }

        [Test]
        public async Task Restore_RestoresSoftDeletedLead()
        {
            var id = await _repository.Leads.Create(
                new Lead
                {
                    ContactId = _contactId,
                    SalesRepId = _employeeId,
                    Status = LeadStatus.Contacted,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );
            await _repository.Leads.SoftDelete(id, CancellationToken.None);

            var affectedRows = await _repository.Leads.Restore(id, CancellationToken.None);
            var restored = await _repository.Leads.GetById(id, CancellationToken.None);

            Assert.Multiple(() =>
            {
                Assert.That(affectedRows, Is.EqualTo(1));
                Assert.That(restored, Is.Not.Null);
                Assert.That(restored!.ContactId, Is.EqualTo(_contactId));
            });
        }

        [Test]
        public async Task HardDelete_RemovesSoftDeletedLeadOnly()
        {
            var activeLeadId = await _repository.Leads.Create(
                new Lead
                {
                    ContactId = _contactId,
                    SalesRepId = _employeeId,
                    Status = LeadStatus.Contacted,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );
            var deletedLeadId = await _repository.Leads.Create(
                new Lead
                {
                    ContactId = _contactId,
                    SalesRepId = _employeeId,
                    Status = LeadStatus.Qualified,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );
            await _repository.Leads.SoftDelete(deletedLeadId, CancellationToken.None);

            var activeRows = await _repository.Leads.HardDelete(
                activeLeadId,
                CancellationToken.None
            );
            var deletedRows = await _repository.Leads.HardDelete(
                deletedLeadId,
                CancellationToken.None
            );
            var activeLead = await _repository.Leads.GetById(activeLeadId, CancellationToken.None);
            var deletedLead = await _repository.Leads.GetById(
                deletedLeadId,
                CancellationToken.None,
                deletedOnly: true
            );

            Assert.Multiple(() =>
            {
                Assert.That(activeRows, Is.EqualTo(0));
                Assert.That(deletedRows, Is.EqualTo(1));
                Assert.That(activeLead, Is.Not.Null);
                Assert.That(deletedLead, Is.Null);
            });
        }

        [Test]
        public async Task GetBySalesRepId_ReturnsRequestedPageOnly()
        {
            for (var i = 0; i < 3; i++)
            {
                await _repository.Leads.Create(
                    new Lead
                    {
                        ContactId = _contactId,
                        SalesRepId = _employeeId,
                        Status = LeadStatus.Contacted,
                        CreatedAt = DateTime.UtcNow.AddMinutes(i),
                    },
                    CancellationToken.None
                );
            }

            var leads = await _repository.Leads.GetBySalesRepId(
                _employeeId,
                2,
                1,
                null,
                CancellationToken.None
            );

            Assert.Multiple(() =>
            {
                Assert.That(leads.Items, Has.Count.EqualTo(1));
                Assert.That(leads.TotalCount, Is.EqualTo(3));
                Assert.That(leads.Page, Is.EqualTo(2));
                Assert.That(leads.PageSize, Is.EqualTo(1));
                Assert.That(leads.TotalPages, Is.EqualTo(3));
            });
        }

        [Test]
        public async Task GetBySalesRepId_SearchFiltersBeforePaging()
        {
            var otherCompanyId = await _repository.Companies.Create(
                new Company { Name = "Other Company", Industry = CompanyIndustry.Tech },
                CancellationToken.None
            );

            var matchingContactId = await _repository.Contacts.Create(
                new Contact
                {
                    Name = "Alice Search",
                    Email = "alice@test.com",
                    CompanyId = _companyId,
                    CreatedBy = _employeeId,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );

            var otherContactId = await _repository.Contacts.Create(
                new Contact
                {
                    Name = "Bob Other",
                    Email = "bob@test.com",
                    CompanyId = otherCompanyId,
                    CreatedBy = _employeeId,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );

            await _repository.Leads.Create(
                new Lead
                {
                    ContactId = matchingContactId,
                    SalesRepId = _employeeId,
                    Status = LeadStatus.Contacted,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );

            await _repository.Leads.Create(
                new Lead
                {
                    ContactId = otherContactId,
                    SalesRepId = _employeeId,
                    Status = LeadStatus.Contacted,
                    CreatedAt = DateTime.UtcNow.AddMinutes(1),
                },
                CancellationToken.None
            );

            var leads = await _repository.Leads.GetBySalesRepId(
                _employeeId,
                1,
                50,
                "Search",
                CancellationToken.None
            );

            Assert.Multiple(() =>
            {
                Assert.That(leads.Items, Has.Count.EqualTo(1));
                Assert.That(leads.TotalCount, Is.EqualTo(1));
                Assert.That(leads.Items[0].ContactName, Is.EqualTo("Alice Search"));
            });
        }
    }
}
