using SalesPlatform.Domain.Enums;
using SalesPlatform.Domain.Entities;
using SalesPlatform.Infrastructure.Data;
using SalesPlatform.Infrastructure.Data.Repositories;

namespace SalesPlatform.Infrastructure.Tests.Repositories
{
    [TestFixture]
    [NonParallelizable]
    public class ContactRepositoryTests
    {
        protected DbConnectionFactory Factory = null!;
        protected CompanyRepository CompanyRepo = null!;
        protected ContactRepository ContactRepo = null!;
        protected EmployeeRepository EmployeeRepo = null!;

        private long _companyId;
        private long _employeeId;

        [SetUp]
        public async Task SetUp()
        {
            Factory = new DbConnectionFactory("SALESPLATFORM_TEST_DB_CONNECTION");

            CompanyRepo = new CompanyRepository(Factory);
            ContactRepo = new ContactRepository(Factory);
            EmployeeRepo = new EmployeeRepository(Factory);

            // Inserting a company for FK
            _companyId = await CompanyRepo.Create(new Company
            {
                Name = "Test Company",
                Industry = 0,
                CreatedAt = DateTime.UtcNow
            });

            // Inserting an employee for FK (CreatedBy)
            _employeeId = await EmployeeRepo.Create(new Employee()
            {
                Name = "Test Employee",
                Email = "employee@test.com",
                CreatedAt = DateTime.UtcNow,
                Role = EmployeeRole.SalesRep
            });
        }

        [TearDown]
        public async Task TearDown()
        {
            // Temporarily disabling FK checks to ensure error-safe teardown
            // Will be using this approach moving forward
            var sql = $"""
                    SET FOREIGN_KEY_CHECKS=0;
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
            var contact = new Contact
            {
                CompanyId = _companyId,
                Name = "Alice Smith",
                Email = "alice@test.com",
                Phone = null,
                CreatedBy = _employeeId,
                LastContactedOn = null,
                CreatedAt = DateTime.UtcNow
            };

            var id = await ContactRepo.Create(contact);
            var fetched = await ContactRepo.GetById(id);

            Assert.Multiple(() =>
            {
                Assert.That(fetched, Is.Not.Null);
                Assert.That(fetched!.Name, Is.EqualTo(contact.Name));
                Assert.That(fetched.Email, Is.EqualTo(contact.Email));
                Assert.That(fetched.Phone, Is.Null);
                Assert.That(fetched.CreatedBy, Is.EqualTo(_employeeId));
            });
        }

        [Test]
        public async Task GetByCompanyId_ReturnsAllContacts()
        {
            await ContactRepo.Create(new Contact
            {
                CompanyId = _companyId,
                Name = "Bob",
                Email = "bob@test.com",
                Phone = "12345",
                CreatedBy = _employeeId,
                CreatedAt = DateTime.UtcNow
            });
            await ContactRepo.Create(new Contact
            {
                CompanyId = _companyId,
                Name = "Carol",
                Email = "carol@test.com",
                Phone = null,
                CreatedBy = _employeeId,
                CreatedAt = DateTime.UtcNow
            });

            var list = await ContactRepo.GetByCompanyId(_companyId);

            Assert.Multiple(() =>
            {
                Assert.That(list, Has.Count.EqualTo(2));
                Assert.That(list.Any(c => c.Name == "Bob"));
                Assert.That(list.Any(c => c.Name == "Carol"));
            });
        }

        [Test]
        public async Task Update_Works()
        {
            var id = await ContactRepo.Create(new Contact
            {
                CompanyId = _companyId,
                Name = "Dave",
                Email = "dave@test.com",
                Phone = null,
                CreatedBy = _employeeId,
                CreatedAt = DateTime.UtcNow
            });

            var fetched = await ContactRepo.GetById(id);
            Assert.That(fetched, Is.Not.Null);

            fetched.Name = "David Updated";
            fetched.Email = "david@test.com";
            fetched.Phone = "98765";
            fetched.LastContactedOn = DateTime.UtcNow;

            await ContactRepo.Update(fetched);

            var updated = await ContactRepo.GetById(id);

            Assert.Multiple(() =>
            {
                Assert.That(updated, Is.Not.Null);
                Assert.That(updated!.Name, Is.EqualTo("David Updated"));
                Assert.That(updated.Email, Is.EqualTo("david@test.com"));
                Assert.That(updated.Phone, Is.EqualTo("98765"));
                Assert.That(updated.LastContactedOn, Is.Not.Null);
            });
        }

        [Test]
        public async Task Delete_Works()
        {
            var id = await ContactRepo.Create(new Contact
            {
                CompanyId = _companyId,
                Name = "Eve",
                Email = "eve@test.com",
                Phone = null,
                CreatedBy = _employeeId,
                CreatedAt = DateTime.UtcNow
            });

            await ContactRepo.Delete(id);

            var deleted = await ContactRepo.GetById(id);

            Assert.That(deleted, Is.Null);
        }
    }
}
