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

        private LeadRepository _leadsRepo = null!;
        private EmployeeRepository _employeesRepo = null!;
        private CompanyRepository _companiesRepo = null!;
        private ContactRepository _contactsRepo = null!;

        private long _employeeId;
        private long _companyId;
        private long _contactId;

        [SetUp]
        public async Task SetUp()
        {
            _factory = new DbConnectionFactory("SALESPLATFORM_TEST_DB_CONNECTION");
            _unitOfWork = await UnitOfWork.CreateAsync(_factory);

            _leadsRepo = new LeadRepository(_unitOfWork);
            _employeesRepo = new EmployeeRepository(_unitOfWork);
            _companiesRepo = new CompanyRepository(_unitOfWork);
            _contactsRepo = new ContactRepository(_unitOfWork);

            _employeeId = await _employeesRepo.Create(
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

            _companyId = await _companiesRepo.Create(
                new Company
                {
                    Name = "Test Company",
                    Industry = CompanyIndustry.Tech,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );

            _contactId = await _contactsRepo.Create(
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

            var id = await _leadsRepo.Create(lead, CancellationToken.None);
            var fetched = await _leadsRepo.GetById(id, CancellationToken.None);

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
            await _leadsRepo.Create(
                new Lead
                {
                    ContactId = _contactId,
                    SalesRepId = _employeeId,
                    Status = LeadStatus.Contacted,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );

            var leads = await _leadsRepo.GetByContactId(_contactId, CancellationToken.None);

            Assert.Multiple(() =>
            {
                Assert.That(leads, Has.Count.EqualTo(1));
                Assert.That(leads[0].ContactEmail, Is.EqualTo("contact@test.com"));
            });
        }

        [Test]
        public async Task GetBySalesRepId_ReturnsLeads()
        {
            await _leadsRepo.Create(
                new Lead
                {
                    ContactId = _contactId,
                    SalesRepId = _employeeId,
                    Status = LeadStatus.Contacted,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );

            var leads = await _leadsRepo.GetBySalesRepId(_employeeId, CancellationToken.None);

            Assert.Multiple(() =>
            {
                Assert.That(leads, Has.Count.EqualTo(1));
                Assert.That(leads[0].SalesRepName, Is.EqualTo("SalesRep Test"));
            });
        }

        [Test]
        public async Task UpdateStatus_Works()
        {
            var id = await _leadsRepo.Create(
                new Lead
                {
                    ContactId = _contactId,
                    SalesRepId = _employeeId,
                    Status = LeadStatus.Contacted,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );

            await _leadsRepo.UpdateStatus(id, LeadStatus.Contacted, CancellationToken.None);
            var lead = await _leadsRepo.GetById(id, CancellationToken.None);

            Assert.That(lead!.Status, Is.EqualTo(LeadStatus.Contacted));
        }

        [Test]
        public async Task Delete_WorksAndPreservesContactAndEmployeeRecords()
        {
            var id = await _leadsRepo.Create(
                new Lead
                {
                    ContactId = _contactId,
                    SalesRepId = _employeeId,
                    Status = LeadStatus.Contacted,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );

            await _leadsRepo.Delete(id, CancellationToken.None);

            var fetchedLead = await _leadsRepo.GetById(id, CancellationToken.None);
            var fetchedContact = await _contactsRepo.GetById(_contactId, CancellationToken.None);
            var fetchedEmployee = await _employeesRepo.GetById(_employeeId, CancellationToken.None);

            Assert.Multiple(() =>
            {
                Assert.That(fetchedLead, Is.Null);
                Assert.That(fetchedContact, Is.Not.Null);
                Assert.That(fetchedEmployee, Is.Not.Null);
            });
        }
    }
}
