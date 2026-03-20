using SalesPlatform.Domain.Entities;
using SalesPlatform.Domain.Enums;
using SalesPlatform.Infrastructure.Data;
using SalesPlatform.Infrastructure.Data.Repositories;

namespace SalesPlatform.Infrastructure.Tests.Repositories
{
    [TestFixture]
    [NonParallelizable]
    public class ContactRepositoryTests
    {
        private DbConnectionFactory _factory = null!;
        private UnitOfWork _unitOfWork = null!;

        private CompanyRepository _companyRepo = null!;
        private ContactRepository _contactRepo = null!;
        private EmployeeRepository _employeeRepo = null!;

        private long _companyId;
        private long _employeeId;

        [SetUp]
        public async Task SetUp()
        {
            _factory = new DbConnectionFactory("SALESPLATFORM_TEST_DB_CONNECTION");
            _unitOfWork = await UnitOfWork.CreateAsync(_factory);

            _companyRepo = new CompanyRepository(_unitOfWork);
            _contactRepo = new ContactRepository(_unitOfWork);
            _employeeRepo = new EmployeeRepository(_unitOfWork);

            // Inserting a company for FK
            _companyId = await _companyRepo.Create(
                new Company
                {
                    Name = "Test Company",
                    Industry = 0,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );

            // Inserting an employee for FK (CreatedBy)
            _employeeId = await _employeeRepo.Create(
                new Employee()
                {
                    Name = "Test Employee",
                    Email = "employee@test.com",
                    PasswordHash = string.Empty,
                    CreatedAt = DateTime.UtcNow,
                    Role = EmployeeRole.SalesRep,
                },
                CancellationToken.None
            );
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

            await using var db = await _factory.OpenConnectionAsync();
            await using var cmd = db.CreateCommand(sql);

            await cmd.ExecuteNonQueryAsync();

            await _unitOfWork.DisposeAsync();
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
                CreatedAt = DateTime.UtcNow,
            };

            var id = await _contactRepo.Create(contact, CancellationToken.None);
            var fetched = await _contactRepo.GetById(id, CancellationToken.None);

            Assert.Multiple(() =>
            {
                Assert.That(fetched, Is.Not.Null);
                Assert.That(fetched!.Name, Is.EqualTo(contact.Name));
                Assert.That(fetched.Email, Is.EqualTo(contact.Email));
                Assert.That(fetched.Phone, Is.Null);
            });
        }

        [Test]
        public async Task GetByCompanyId_ReturnsAllContacts()
        {
            await _contactRepo.Create(
                new Contact
                {
                    CompanyId = _companyId,
                    Name = "Bob",
                    Email = "bob@test.com",
                    Phone = "12345",
                    CreatedBy = _employeeId,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );
            await _contactRepo.Create(
                new Contact
                {
                    CompanyId = _companyId,
                    Name = "Carol",
                    Email = "carol@test.com",
                    Phone = null,
                    CreatedBy = _employeeId,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );

            var list = await _contactRepo.GetByCompanyId(_companyId, CancellationToken.None);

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
            var id = await _contactRepo.Create(
                new Contact
                {
                    CompanyId = _companyId,
                    Name = "Dave",
                    Email = "dave@test.com",
                    Phone = null,
                    CreatedBy = _employeeId,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );

            var fetched = await _contactRepo.GetById(id, CancellationToken.None);
            Assert.That(fetched, Is.Not.Null);

            var updatedContact = new Contact()
            {
                Id = fetched.Id,
                Name = "David Updated",
                Email = "david@test.com",
                Phone = "98765",
                LastContactedOn = DateTime.UtcNow,
            };
            await _contactRepo.Update(updatedContact, CancellationToken.None);

            var updatedFetched = await _contactRepo.GetById(id, CancellationToken.None);

            Assert.Multiple(() =>
            {
                Assert.That(updatedFetched, Is.Not.Null);
                Assert.That(updatedFetched!.Name, Is.EqualTo("David Updated"));
                Assert.That(updatedFetched.Email, Is.EqualTo("david@test.com"));
                Assert.That(updatedFetched.Phone, Is.EqualTo("98765"));
                Assert.That(updatedFetched.LastContactedOn, Is.Not.Null);
            });
        }

        [Test]
        public async Task Delete_Works()
        {
            var id = await _contactRepo.Create(
                new Contact
                {
                    CompanyId = _companyId,
                    Name = "Eve",
                    Email = "eve@test.com",
                    Phone = null,
                    CreatedBy = _employeeId,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );

            await _contactRepo.Delete(id, CancellationToken.None);

            var deleted = await _contactRepo.GetById(id, CancellationToken.None);

            Assert.That(deleted, Is.Null);
        }
    }
}
