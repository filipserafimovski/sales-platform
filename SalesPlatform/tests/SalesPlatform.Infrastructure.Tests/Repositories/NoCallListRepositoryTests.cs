using MySqlConnector;
using SalesPlatform.Application.Common.Sorting;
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

        private Repository _repository = null!;

        private long _companyId;
        private long _employeeId;
        private long _contactId;

        [SetUp]
        public async Task SetUp()
        {
            _factory = new DbConnectionFactory("SALESPLATFORM_TEST_DB_CONNECTION");
            _unitOfWork = await UnitOfWork.CreateAsync(_factory);

            _repository = new Repository(_unitOfWork, _factory);

            _companyId = await _repository.Companies.Create(
                new Company
                {
                    Name = "TestCompany",
                    Industry = CompanyIndustry.Retail,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );

            _employeeId = await _repository.Employees.Create(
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

            _contactId = await _repository.Contacts.Create(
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
            var entryId = await _repository.NoCallList.AddContactEntry(
                contactId: _contactId,
                reason: "Legal threat",
                createdBy: _employeeId,
                CancellationToken.None
            );
            var fetched = await _repository.NoCallList.GetByContactId(
                _contactId,
                CancellationToken.None
            );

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
            var entryId = await _repository.NoCallList.AddCompanyEntry(
                companyId: _companyId,
                reason: "Hostile behavior",
                createdBy: _employeeId,
                CancellationToken.None
            );
            var fetched = await _repository.NoCallList.GetByCompanyId(
                _companyId,
                CancellationToken.None
            );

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
            await _repository.NoCallList.HardDeleteEntry(_contactId, CancellationToken.None);

            var fetched = await _repository.NoCallList.GetByContactId(
                _contactId,
                CancellationToken.None
            );
            Assert.That(fetched, Is.Null);
        }

        [Test]
        public async Task HardDeleteByContactId_DeletesContactEntry()
        {
            await _repository.NoCallList.AddContactEntry(
                contactId: _contactId,
                reason: "Contact restriction",
                createdBy: _employeeId,
                CancellationToken.None
            );

            var rows = await _repository.NoCallList.HardDeleteByContactId(
                _contactId,
                CancellationToken.None
            );
            var fetched = await _repository.NoCallList.GetByContactId(
                _contactId,
                CancellationToken.None
            );

            Assert.Multiple(() =>
            {
                Assert.That(rows, Is.EqualTo(1));
                Assert.That(fetched, Is.Null);
            });
        }

        [Test]
        public async Task HardDeleteByCompanyId_DeletesCompanyEntry()
        {
            await _repository.NoCallList.AddCompanyEntry(
                companyId: _companyId,
                reason: "Company restriction",
                createdBy: _employeeId,
                CancellationToken.None
            );

            var rows = await _repository.NoCallList.HardDeleteByCompanyId(
                _companyId,
                CancellationToken.None
            );
            var fetched = await _repository.NoCallList.GetByCompanyId(
                _companyId,
                CancellationToken.None
            );

            Assert.Multiple(() =>
            {
                Assert.That(rows, Is.EqualTo(1));
                Assert.That(fetched, Is.Null);
            });
        }

        [Test]
        public async Task IsBlocked_ReturnsTrueIfExists()
        {
            await _repository.NoCallList.AddContactEntry(
                contactId: _contactId,
                reason: "Legal",
                createdBy: _employeeId,
                CancellationToken.None
            );

            var contactBlocked = await _repository.NoCallList.IsContactBlocked(
                _contactId,
                CancellationToken.None
            );
            var companyBlocked = await _repository.NoCallList.IsCompanyBlocked(
                999,
                CancellationToken.None
            );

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
            await _repository.NoCallList.AddContactEntry(
                contactId: _contactId,
                reason: "Reason 1",
                createdBy: _employeeId,
                CancellationToken.None
            );

            Assert.ThrowsAsync<EntityAlreadyBlockedException>(async () =>
                await _repository.NoCallList.AddContactEntry(
                    contactId: _contactId,
                    reason: "Reason 2",
                    createdBy: _employeeId,
                    CancellationToken.None
                )
            );

            // Company
            await _repository.NoCallList.AddCompanyEntry(
                companyId: _companyId,
                reason: "Reason A",
                createdBy: _employeeId,
                CancellationToken.None
            );

            var ex2 = Assert.ThrowsAsync<EntityAlreadyBlockedException>(async () =>
                await _repository.NoCallList.AddCompanyEntry(
                    companyId: _companyId,
                    reason: "Reason B",
                    createdBy: _employeeId,
                    CancellationToken.None
                )
            );

            Assert.That(ex2!.Message, Does.Contain("Company is already on the No-Call-List"));
        }

        [Test]
        public async Task GetAll_Works()
        {
            var contactEntryId = await _repository.NoCallList.AddContactEntry(
                contactId: _contactId,
                reason: "Legal threat",
                createdBy: _employeeId,
                CancellationToken.None
            );

            var companyEntryId = await _repository.NoCallList.AddCompanyEntry(
                companyId: _companyId,
                reason: "Hostile behavior",
                createdBy: _employeeId,
                CancellationToken.None
            );

            var noCallList = await _repository.NoCallList.GetAll(
                1,
                50,
                null,
                CancellationToken.None
            );

            var contactEntry = noCallList.Items.First(n => n.ContactId != null);
            var companyEntry = noCallList.Items.First(n => n.ContactId == null);

            Assert.Multiple(() =>
            {
                Assert.That(noCallList.Items, Has.Count.EqualTo(2));
                Assert.That(noCallList.TotalCount, Is.EqualTo(2));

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

        [Test]
        public async Task GetAll_ReturnsRequestedPageOnly()
        {
            await _repository.NoCallList.AddContactEntry(
                contactId: _contactId,
                reason: "Reason 1",
                createdBy: _employeeId,
                CancellationToken.None
            );

            var secondContactId = await _repository.Contacts.Create(
                new Contact
                {
                    CompanyId = _companyId,
                    Name = "Second Contact",
                    Email = "second@email.com",
                    CreatedBy = _employeeId,
                    CreatedAt = DateTime.UtcNow.AddMinutes(1),
                },
                CancellationToken.None
            );

            await _repository.NoCallList.AddContactEntry(
                contactId: secondContactId,
                reason: "Reason 2",
                createdBy: _employeeId,
                CancellationToken.None
            );

            var page = await _repository.NoCallList.GetAll(2, 1, null, CancellationToken.None);

            Assert.Multiple(() =>
            {
                Assert.That(page.Items, Has.Count.EqualTo(1));
                Assert.That(page.TotalCount, Is.EqualTo(2));
                Assert.That(page.Page, Is.EqualTo(2));
                Assert.That(page.PageSize, Is.EqualTo(1));
                Assert.That(page.TotalPages, Is.EqualTo(2));
            });
        }

        [Test]
        public async Task GetAll_WithCompanySearch_FindsContactAndCompanyEntries()
        {
            await _repository.NoCallList.AddContactEntry(
                contactId: _contactId,
                reason: "Contact restriction",
                createdBy: _employeeId,
                CancellationToken.None
            );
            await _repository.NoCallList.AddCompanyEntry(
                companyId: _companyId,
                reason: "Company restriction",
                createdBy: _employeeId,
                CancellationToken.None
            );

            var noCallList = await _repository.NoCallList.GetAll(
                1,
                50,
                "testcompany",
                CancellationToken.None
            );

            Assert.Multiple(() =>
            {
                Assert.That(noCallList.Items, Has.Count.EqualTo(2));
                Assert.That(noCallList.TotalCount, Is.EqualTo(2));
                Assert.That(noCallList.Items.All(e => e.CompanyName == "TestCompany"));
            });
        }

        [Test]
        public async Task GetAll_WithEntitySort_OrdersCompanyEntriesByCompanyName()
        {
            var alphaCompanyId = await _repository.Companies.Create(
                new Company
                {
                    Name = "Alpha Company",
                    Industry = CompanyIndustry.Retail,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );

            await _repository.NoCallList.AddCompanyEntry(
                companyId: _companyId,
                reason: "Zed restriction",
                createdBy: _employeeId,
                CancellationToken.None
            );
            await _repository.NoCallList.AddCompanyEntry(
                companyId: alphaCompanyId,
                reason: "Alpha restriction",
                createdBy: _employeeId,
                CancellationToken.None
            );

            var noCallList = await _repository.NoCallList.GetAll(
                1,
                50,
                null,
                CancellationToken.None,
                sortBy: "Entity",
                sortDirection: SortDirection.Asc
            );

            Assert.Multiple(() =>
            {
                Assert.That(
                    noCallList.Items.Select(e => e.CompanyName).ToArray(),
                    Is.EqualTo(new[] { "Alpha Company", "TestCompany" })
                );
                Assert.That(noCallList.TotalCount, Is.EqualTo(2));
            });
        }
    }
}
