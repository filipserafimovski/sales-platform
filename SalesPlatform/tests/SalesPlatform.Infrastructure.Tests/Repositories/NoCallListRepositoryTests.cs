using MySqlConnector;
using SalesPlatform.Infrastructure.Data;
using Enums = SalesPlatform.Domain.Enums;
using Entities = SalesPlatform.Domain.Entities;
using SalesPlatform.Infrastructure.Data.Repositories;

namespace SalesPlatform.Infrastructure.Tests.Repositories
{
    [TestFixture]
    [NonParallelizable]
    public class NoCallListRepositoryTests
    {
        private DbConnectionFactory _factory = null!;
        private UnitOfWork _unitOfWork = null!;
        
        private NoCallListRepository _nclRepo = null!;
        private ContactRepository _contactRepo = null!;
        private CompanyRepository _companyRepo = null!;
        private EmployeeRepository _employeeRepo = null!;

        private long _companyId;
        private long _employeeId;
        private long _contactId;

        [SetUp]
        public async Task SetUp()
        {
            _factory = new DbConnectionFactory("SALESPLATFORM_TEST_DB_CONNECTION");
            _unitOfWork = await UnitOfWork.CreateAsync(_factory);
            
            _nclRepo = new NoCallListRepository(_unitOfWork);
            _contactRepo = new ContactRepository(_unitOfWork);
            _companyRepo = new CompanyRepository(_unitOfWork);
            _employeeRepo = new EmployeeRepository(_unitOfWork);

            _companyId = await _companyRepo.Create(
                new Entities.Company
                {
                    Name = "TestCompany",
                    Industry = Enums.CompanyIndustry.Retail,
                    CreatedAt = DateTime.UtcNow
                }
            );

            _employeeId = await _employeeRepo.Create(
                new Entities.Employee
                {
                    Name = "TestEmployee",
                    Email = "test@employee.com",
                    PasswordHash = string.Empty,
                    Role = Enums.EmployeeRole.Admin,
                    CreatedAt = DateTime.UtcNow
                }
            );

            _contactId = await _contactRepo.Create(
                new Entities.Contact
                {
                    CompanyId = _companyId,
                    Name = "TestContact",
                    Email = "test@email.com",
                    CreatedBy = _employeeId,
                    CreatedAt = DateTime.UtcNow
                }
            );
        }

        [TearDown]
        public async Task TearDown()
        {
            var sql = $"""
                SET FOREIGN_KEY_CHECKS=0;
                TRUNCATE TABLE sales_Contacts;
                TRUNCATE TABLE operations_Employees;
                TRUNCATE TABLE operations_Companies;
                TRUNCATE TABLE sales_NoCallList;
                SET FOREIGN_KEY_CHECKS=1;
                """;

            await using var db = await _factory.OpenConnectionAsync();
            await using var cmd = db.CreateCommand(sql);
            
            await cmd.ExecuteNonQueryAsync();

            await _unitOfWork.DisposeAsync();
        }

        [Test]
        public async Task AddContactEntry_CreatesEntry()
        {
            var entryId = await _nclRepo.AddContactEntry(
                contactId: _contactId, 
                reason: "Legal threat", 
                createdBy: _employeeId
            );
            var fetched = await _nclRepo.GetByContactId(_contactId);

            Assert.Multiple(() =>
            {
                Assert.That(entryId, Is.GreaterThan(0));
                Assert.That(fetched, Is.Not.Null);
                Assert.That(fetched!.ContactId, Is.EqualTo(_contactId));
                Assert.That(fetched.Reason, Is.EqualTo("Legal threat"));
                Assert.That(fetched.CreatedBy, Is.EqualTo(_employeeId));
            });
        }

        [Test]
        public async Task AddCompanyEntry_CreatesEntry()
        {
            var entryId = await _nclRepo.AddCompanyEntry(
                companyId: _companyId, 
                reason: "Hostile behavior", 
                createdBy: _employeeId
            );
            var fetched = await _nclRepo.GetByCompanyId(_companyId);

            Assert.Multiple(() =>
            {
                Assert.That(entryId, Is.GreaterThan(0));
                Assert.That(fetched, Is.Not.Null);
                Assert.That(fetched!.CompanyId, Is.EqualTo(_companyId));
                Assert.That(fetched.Reason, Is.EqualTo("Hostile behavior"));
            });
        }

        [Test]
        public async Task RemoveEntry_DeletesEntry()
        {
            await _nclRepo.RemoveEntry(_contactId);

            var fetched = await _nclRepo.GetByContactId(_contactId);
            Assert.That(fetched, Is.Null);
        }

        [Test]
        public async Task IsBlocked_ReturnsTrueIfExists()
        {
            await _nclRepo.AddContactEntry(
                contactId: _contactId, 
                reason: "Legal", 
                createdBy: _employeeId
            );

            var contactBlocked = await _nclRepo.IsContactBlocked(_contactId);
            var companyBlocked = await _nclRepo.IsCompanyBlocked(999);

            Assert.Multiple(() =>
            {
                Assert.That(contactBlocked, Is.True);
                Assert.That(companyBlocked, Is.False);
            });
        }

        [Test]
        public async Task CannotAddDuplicateContactOrCompany()
        {
            // Contact
            await _nclRepo.AddContactEntry(
                contactId: _contactId,
                reason: "Reason 1", 
                createdBy: _employeeId
            );

            var ex = Assert.ThrowsAsync<MySqlException>(async () =>
                await _nclRepo.AddContactEntry(
                    contactId: _contactId, 
                    reason: "Reason 2", 
                    createdBy: _employeeId
                )
            );

            Assert.That(ex!.Message, Does.Contain("Duplicate"));

            // Company
            await _nclRepo.AddCompanyEntry(
                companyId: _companyId, 
                reason: "Reason A", 
                createdBy: _employeeId
            );

            var ex2 = Assert.ThrowsAsync<MySqlException>(async () =>
                await _nclRepo.AddCompanyEntry(
                    companyId: _companyId, 
                    reason: "Reason B", 
                    createdBy: _employeeId
                )
            );

            Assert.That(ex2!.Message, Does.Contain("Duplicate"));
        }
    }
}
