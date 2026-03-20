using MySqlConnector;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Domain.Entities;
using SalesPlatform.Domain.Enums;
using SalesPlatform.Infrastructure.Data;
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
                new Company
                {
                    Name = "TestCompany",
                    Industry = CompanyIndustry.Retail,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );

            _employeeId = await _employeeRepo.Create(
                new Employee
                {
                    Name = "TestEmployee",
                    Email = "test@employee.com",
                    PasswordHash = string.Empty,
                    Role = EmployeeRole.Admin,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );

            _contactId = await _contactRepo.Create(
                new Contact
                {
                    CompanyId = _companyId,
                    Name = "TestContact",
                    Email = "test@email.com",
                    CreatedBy = _employeeId,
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
                createdBy: _employeeId,
                CancellationToken.None
            );
            var fetched = await _nclRepo.GetByContactId(_contactId, CancellationToken.None);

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
                createdBy: _employeeId,
                CancellationToken.None
            );
            var fetched = await _nclRepo.GetByCompanyId(_companyId, CancellationToken.None);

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
            await _nclRepo.RemoveEntry(_contactId, CancellationToken.None);

            var fetched = await _nclRepo.GetByContactId(_contactId, CancellationToken.None);
            Assert.That(fetched, Is.Null);
        }

        [Test]
        public async Task IsBlocked_ReturnsTrueIfExists()
        {
            await _nclRepo.AddContactEntry(
                contactId: _contactId,
                reason: "Legal",
                createdBy: _employeeId,
                CancellationToken.None
            );

            var contactBlocked = await _nclRepo.IsContactBlocked(
                _contactId,
                CancellationToken.None
            );
            var companyBlocked = await _nclRepo.IsCompanyBlocked(999, CancellationToken.None);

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
                createdBy: _employeeId,
                CancellationToken.None
            );

            Assert.ThrowsAsync<ContactAlreadyHandledException>(async () =>
                await _nclRepo.AddContactEntry(
                    contactId: _contactId,
                    reason: "Reason 2",
                    createdBy: _employeeId,
                    CancellationToken.None
                )
            );

            // Company
            await _nclRepo.AddCompanyEntry(
                companyId: _companyId,
                reason: "Reason A",
                createdBy: _employeeId,
                CancellationToken.None
            );

            var ex2 = Assert.ThrowsAsync<MySqlException>(async () =>
                await _nclRepo.AddCompanyEntry(
                    companyId: _companyId,
                    reason: "Reason B",
                    createdBy: _employeeId,
                    CancellationToken.None
                )
            );

            Assert.That(ex2!.Message, Does.Contain("Duplicate"));
        }

        [Test]
        public async Task GetAll_Works()
        {
            var contactEntryId = await _nclRepo.AddContactEntry(
                contactId: _contactId,
                reason: "Legal threat",
                createdBy: _employeeId,
                CancellationToken.None
            );

            var companyEntryId = await _nclRepo.AddCompanyEntry(
                companyId: _companyId,
                reason: "Hostile behavior",
                createdBy: _employeeId,
                CancellationToken.None
            );

            var noCallList = await _nclRepo.GetAll(CancellationToken.None);

            var contactEntry = noCallList.First(n => n.ContactId != null);
            var companyEntry = noCallList.First(n => n.ContactId == null);

            Assert.Multiple(() =>
            {
                Assert.That(noCallList, Has.Count.EqualTo(2));

                Assert.That(contactEntry.Id, Is.EqualTo(contactEntryId));
                Assert.That(contactEntry.ContactId, Is.EqualTo(_contactId));
                Assert.That(contactEntry.CompanyId, Is.Null);
                Assert.That(contactEntry.ContactName, Is.EqualTo("TestContact"));
                Assert.That(contactEntry.ContactEmail, Is.EqualTo("test@email.com"));
                Assert.That(contactEntry.CompanyName, Is.EqualTo("TestCompany"));
                Assert.That(contactEntry.Reason, Is.EqualTo("Legal threat"));
                Assert.That(contactEntry.CreatedBy, Is.EqualTo(_employeeId));
                Assert.That(contactEntry.ExpiresAt, Is.Not.Null);

                Assert.That(companyEntry.Id, Is.EqualTo(companyEntryId));
                Assert.That(companyEntry.ContactId, Is.Null);
                Assert.That(companyEntry.CompanyId, Is.EqualTo(_companyId));
                Assert.That(companyEntry.ContactName, Is.Null);
                Assert.That(companyEntry.ContactEmail, Is.Null);
                Assert.That(companyEntry.CompanyName, Is.EqualTo("TestCompany"));
                Assert.That(companyEntry.Reason, Is.EqualTo("Hostile behavior"));
                Assert.That(companyEntry.CreatedBy, Is.EqualTo(_employeeId));
                Assert.That(companyEntry.ExpiresAt, Is.Null);
            });
        }
    }
}
