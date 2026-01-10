using SalesPlatform.Domain.Enums;
using SalesPlatform.Domain.Entities;
using SalesPlatform.Infrastructure.Data;
using SalesPlatform.Infrastructure.Data.Repositories;

namespace SalesPlatform.Infrastructure.Tests.Repositories
{
    [TestFixture]
    [NonParallelizable]
    public class LeadRepositoryTests
    {
        protected DbConnectionFactory Factory = null!;
        protected LeadRepository LeadsRepo = null!;
        protected EmployeeRepository EmployeesRepo = null!;
        protected CompanyRepository CompaniesRepo = null!;
        protected ContactRepository ContactsRepo = null!;

        private long _employeeId;
        private long _companyId;
        private long _contactId;

        [SetUp]
        public async Task SetUp()
        {
            Factory = new DbConnectionFactory("SALESPLATFORM_TEST_DB_CONNECTION");

            LeadsRepo = new LeadRepository(Factory);
            EmployeesRepo = new EmployeeRepository(Factory);
            CompaniesRepo = new CompanyRepository(Factory);
            ContactsRepo = new ContactRepository(Factory);

            _employeeId = await EmployeesRepo.Create(new Employee
            {
                Name = "SalesRep Test",
                Role = EmployeeRole.SalesRep,
                Email = "rep@test.com",
                CreatedAt = DateTime.UtcNow
            });

            _companyId = await CompaniesRepo.Create(new Company
            {
                Name = "Test Company",
                Industry = CompanyIndustry.Tech,
                CreatedAt = DateTime.UtcNow
            });

            _contactId = await ContactsRepo.Create(new Contact
            {
                Name = "Contact Test",
                Email = "contact@test.com",
                Phone = "123456",
                CompanyId = _companyId,
                CreatedBy = _employeeId,
                CreatedAt = DateTime.UtcNow
            });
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

            await using var cmd = await Factory.CreateCommand(sql);
            await cmd.ExecuteNonQueryAsync();
        }

        [Test]
        public async Task CreateAndGetById_Works()
        {
            var lead = new Lead
            {
                ContactId = _contactId,
                SalesRepId = _employeeId,
                Status = LeadStatus.Contacted,
                CreatedAt = DateTime.UtcNow
            };

            var id = await LeadsRepo.Create(lead);
            var fetched = await LeadsRepo.GetById(id);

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
            await LeadsRepo.Create(new Lead { ContactId = _contactId, SalesRepId = _employeeId, Status = LeadStatus.Contacted, CreatedAt = DateTime.UtcNow });

            var leads = await LeadsRepo.GetByContactId(_contactId);

            Assert.Multiple(() =>
            {
                Assert.That(leads, Has.Count.EqualTo(1));
                Assert.That(leads[0].ContactId, Is.EqualTo(_contactId));
            });
        }

        [Test]
        public async Task GetBySalesRepId_ReturnsLeads()
        {
            await LeadsRepo.Create(new Lead { ContactId = _contactId, SalesRepId = _employeeId, Status = LeadStatus.Contacted, CreatedAt = DateTime.UtcNow });

            var leads = await LeadsRepo.GetBySalesRepId(_employeeId);

            Assert.Multiple(() =>
            {
                Assert.That(leads, Has.Count.EqualTo(1));
                Assert.That(leads[0].SalesRepId, Is.EqualTo(_employeeId));
            });
        }

        [Test]
        public async Task UpdateStatus_Works()
        {
            var id = await LeadsRepo.Create(new Lead { ContactId = _contactId, SalesRepId = _employeeId, Status = LeadStatus.Contacted, CreatedAt = DateTime.UtcNow });

            await LeadsRepo.UpdateStatus(id, LeadStatus.Contacted);
            var lead = await LeadsRepo.GetById(id);

            Assert.That(lead!.Status, Is.EqualTo(LeadStatus.Contacted));
        }

        [Test]
        public async Task Delete_WorksAndPreservesContactAndEmployeeRecords()
        {
            var id = await LeadsRepo.Create(new Lead { ContactId = _contactId, SalesRepId = _employeeId, Status = LeadStatus.Contacted, CreatedAt = DateTime.UtcNow });

            await LeadsRepo.Delete(id);
            
            var fetchedLead = await LeadsRepo.GetById(id);
            var fetchedContact = await ContactsRepo.GetById(_contactId);
            var fetchedEmployee = await EmployeesRepo.GetById(_employeeId);

            Assert.Multiple(() =>
            {
                Assert.That(fetchedLead, Is.Null);
                Assert.That(fetchedContact, Is.Not.Null);
                Assert.That(fetchedEmployee, Is.Not.Null);
            });
        }
    }
}
