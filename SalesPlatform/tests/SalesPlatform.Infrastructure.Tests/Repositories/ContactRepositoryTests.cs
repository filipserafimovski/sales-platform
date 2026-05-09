using SalesPlatform.Application.Common.Sorting;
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

        private Repository _repository = null!;

        private long _companyId;
        private long _employeeId;

        [SetUp]
        public async Task SetUp()
        {
            _factory = new DbConnectionFactory("SALESPLATFORM_TEST_DB_CONNECTION");
            _unitOfWork = await UnitOfWork.CreateAsync(_factory);

            _repository = new Repository(_unitOfWork, _factory);

            // Inserting a company for FK
            _companyId = await _repository.Companies.Create(
                new Company
                {
                    Name = "Test Company",
                    Industry = 0,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );

            // Inserting an employee for FK (CreatedBy)
            _employeeId = await _repository.Employees.Create(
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

            var id = await _repository.Contacts.Create(contact, CancellationToken.None);
            var fetched = await _repository.Contacts.GetById(id, CancellationToken.None);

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
            await _repository.Contacts.Create(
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
            await _repository.Contacts.Create(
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

            var list = await _repository.Contacts.GetByCompanyId(
                _companyId,
                1,
                50,
                null,
                CancellationToken.None
            );

            Assert.Multiple(() =>
            {
                Assert.That(list.Items, Has.Count.EqualTo(2));
                Assert.That(list.TotalCount, Is.EqualTo(2));
                Assert.That(list.Items.Any(c => c.Name == "Bob"));
                Assert.That(list.Items.Any(c => c.Name == "Carol"));
            });
        }

        [Test]
        public async Task GetByCompanyId_WithSearchAndSort_FiltersAndOrdersContacts()
        {
            await _repository.Contacts.Create(
                new Contact
                {
                    CompanyId = _companyId,
                    Name = "Beta Buyer",
                    Email = "beta@test.com",
                    Phone = "12345",
                    CreatedBy = _employeeId,
                    CreatedAt = DateTime.UtcNow.AddMinutes(-2),
                },
                CancellationToken.None
            );
            await _repository.Contacts.Create(
                new Contact
                {
                    CompanyId = _companyId,
                    Name = "Alpha Buyer",
                    Email = "alpha@test.com",
                    Phone = null,
                    CreatedBy = _employeeId,
                    CreatedAt = DateTime.UtcNow.AddMinutes(-1),
                },
                CancellationToken.None
            );
            await _repository.Contacts.Create(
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

            var contacts = await _repository.Contacts.GetByCompanyId(
                _companyId,
                1,
                50,
                "buyer",
                CancellationToken.None,
                sortBy: "Name",
                sortDirection: SortDirection.Asc
            );

            Assert.Multiple(() =>
            {
                Assert.That(
                    contacts.Items.Select(c => c.Name).ToArray(),
                    Is.EqualTo(new[] { "Alpha Buyer", "Beta Buyer" })
                );
                Assert.That(contacts.TotalCount, Is.EqualTo(2));
            });
        }

        [Test]
        public async Task GetAll_WithDeletedOnly_ReturnsSoftDeletedContactsOnly()
        {
            await _repository.Contacts.Create(
                new Contact
                {
                    CompanyId = _companyId,
                    Name = "Active Contact",
                    Email = "active-all-contact@test.com",
                    Phone = null,
                    CreatedBy = _employeeId,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );
            var deletedContactId = await _repository.Contacts.Create(
                new Contact
                {
                    CompanyId = _companyId,
                    Name = "Deleted Contact",
                    Email = "deleted-all-contact@test.com",
                    Phone = null,
                    CreatedBy = _employeeId,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );
            await _repository.Contacts.SoftDelete(deletedContactId, CancellationToken.None);

            var deletedContacts = await _repository.Contacts.GetAll(
                1,
                50,
                "deleted",
                CancellationToken.None,
                deletedOnly: true
            );

            Assert.Multiple(() =>
            {
                Assert.That(deletedContacts.Items, Has.Count.EqualTo(1));
                Assert.That(deletedContacts.TotalCount, Is.EqualTo(1));
                Assert.That(deletedContacts.Items[0].Id, Is.EqualTo(deletedContactId));
            });
        }

        [Test]
        public async Task GetIdsByCompanyId_ReturnsOnlyActiveContactIds()
        {
            var activeContactId = await _repository.Contacts.Create(
                new Contact
                {
                    CompanyId = _companyId,
                    Name = "Active",
                    Email = "active@test.com",
                    Phone = null,
                    CreatedBy = _employeeId,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );
            var deletedContactId = await _repository.Contacts.Create(
                new Contact
                {
                    CompanyId = _companyId,
                    Name = "Deleted",
                    Email = "deleted@test.com",
                    Phone = null,
                    CreatedBy = _employeeId,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );
            await _repository.Contacts.SoftDelete(deletedContactId, CancellationToken.None);

            var contactIds = await _repository.Contacts.GetIdsByCompanyId(
                _companyId,
                CancellationToken.None
            );

            Assert.That(contactIds, Is.EqualTo(new[] { activeContactId }));
        }

        [Test]
        public async Task GetIdsByCompanyId_WithIncludeSoftDeleted_ReturnsAllContactIds()
        {
            var activeContactId = await _repository.Contacts.Create(
                new Contact
                {
                    CompanyId = _companyId,
                    Name = "Active Included",
                    Email = "active-included@test.com",
                    Phone = null,
                    CreatedBy = _employeeId,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );
            var deletedContactId = await _repository.Contacts.Create(
                new Contact
                {
                    CompanyId = _companyId,
                    Name = "Deleted Included",
                    Email = "deleted-included@test.com",
                    Phone = null,
                    CreatedBy = _employeeId,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );
            await _repository.Contacts.SoftDelete(deletedContactId, CancellationToken.None);

            var contactIds = await _repository.Contacts.GetIdsByCompanyId(
                _companyId,
                CancellationToken.None,
                includeSoftDeleted: true
            );

            Assert.That(contactIds, Is.EqualTo(new[] { activeContactId, deletedContactId }));
        }

        [Test]
        public async Task GetByCompanyId_WithSearch_FiltersContactsBeforePagination()
        {
            await _repository.Contacts.Create(
                new Contact
                {
                    CompanyId = _companyId,
                    Name = "Alice Buyer",
                    Email = "alice@test.com",
                    Phone = "555-0100",
                    CreatedBy = _employeeId,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );
            await _repository.Contacts.Create(
                new Contact
                {
                    CompanyId = _companyId,
                    Name = "Bob Seller",
                    Email = "bob@test.com",
                    Phone = "555-0200",
                    CreatedBy = _employeeId,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );

            var list = await _repository.Contacts.GetByCompanyId(
                _companyId,
                1,
                50,
                "buyer",
                CancellationToken.None
            );

            Assert.Multiple(() =>
            {
                Assert.That(list.Items, Has.Count.EqualTo(1));
                Assert.That(list.TotalCount, Is.EqualTo(1));
                Assert.That(list.Items.Single().Name, Is.EqualTo("Alice Buyer"));
            });
        }

        [Test]
        public async Task Update_Works()
        {
            var id = await _repository.Contacts.Create(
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

            var fetched = await _repository.Contacts.GetById(id, CancellationToken.None);
            Assert.That(fetched, Is.Not.Null);

            var updatedContact = new Contact()
            {
                Id = fetched.Id,
                Name = "David Updated",
                Email = "david@test.com",
                Phone = "98765",
                LastContactedOn = DateTime.UtcNow,
            };
            await _repository.Contacts.Update(updatedContact, CancellationToken.None);

            var updatedFetched = await _repository.Contacts.GetById(id, CancellationToken.None);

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
        public async Task SoftDelete_Works()
        {
            var id = await _repository.Contacts.Create(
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

            await _repository.Contacts.SoftDelete(id, CancellationToken.None);

            var deleted = await _repository.Contacts.GetById(id, CancellationToken.None);

            Assert.That(deleted, Is.Null);
        }

        [Test]
        public async Task Restore_RestoresSoftDeletedContact()
        {
            var id = await _repository.Contacts.Create(
                new Contact
                {
                    CompanyId = _companyId,
                    Name = "Restore Contact",
                    Email = "restore-contact@test.com",
                    Phone = null,
                    CreatedBy = _employeeId,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );
            await _repository.Contacts.SoftDelete(id, CancellationToken.None);

            var affectedRows = await _repository.Contacts.Restore(id, CancellationToken.None);
            var restored = await _repository.Contacts.GetById(id, CancellationToken.None);

            Assert.Multiple(() =>
            {
                Assert.That(affectedRows, Is.EqualTo(1));
                Assert.That(restored, Is.Not.Null);
                Assert.That(restored!.Name, Is.EqualTo("Restore Contact"));
            });
        }

        [Test]
        public async Task HardDelete_RemovesSoftDeletedContactOnly()
        {
            var activeContactId = await _repository.Contacts.Create(
                new Contact
                {
                    CompanyId = _companyId,
                    Name = "Active Hard Delete",
                    Email = "active-hard-delete-contact@test.com",
                    Phone = null,
                    CreatedBy = _employeeId,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );
            var deletedContactId = await _repository.Contacts.Create(
                new Contact
                {
                    CompanyId = _companyId,
                    Name = "Deleted Hard Delete",
                    Email = "deleted-hard-delete-contact@test.com",
                    Phone = null,
                    CreatedBy = _employeeId,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );
            await _repository.Contacts.SoftDelete(deletedContactId, CancellationToken.None);

            var activeRows = await _repository.Contacts.HardDelete(
                activeContactId,
                CancellationToken.None
            );
            var deletedRows = await _repository.Contacts.HardDelete(
                deletedContactId,
                CancellationToken.None
            );
            var activeContact = await _repository.Contacts.GetById(
                activeContactId,
                CancellationToken.None
            );
            var deletedContact = await _repository.Contacts.GetById(
                deletedContactId,
                CancellationToken.None,
                deletedOnly: true
            );

            Assert.Multiple(() =>
            {
                Assert.That(activeRows, Is.EqualTo(0));
                Assert.That(deletedRows, Is.EqualTo(1));
                Assert.That(activeContact, Is.Not.Null);
                Assert.That(deletedContact, Is.Null);
            });
        }

        [Test]
        public async Task ExistsSoftDeletedByEmail_ReturnsTrueOnlyForSoftDeletedContact()
        {
            var activeId = await _repository.Contacts.Create(
                new Contact
                {
                    CompanyId = _companyId,
                    Name = "Active",
                    Email = "active-soft-check@test.com",
                    Phone = null,
                    CreatedBy = _employeeId,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );
            var deletedId = await _repository.Contacts.Create(
                new Contact
                {
                    CompanyId = _companyId,
                    Name = "Deleted",
                    Email = "deleted-soft-check@test.com",
                    Phone = null,
                    CreatedBy = _employeeId,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );
            await _repository.Contacts.SoftDelete(deletedId, CancellationToken.None);

            var activeExistsAsDeleted = await _repository.Contacts.ExistsSoftDeletedByEmail(
                "active-soft-check@test.com",
                CancellationToken.None
            );
            var deletedExistsAsDeleted = await _repository.Contacts.ExistsSoftDeletedByEmail(
                "deleted-soft-check@test.com",
                CancellationToken.None
            );
            var missingExistsAsDeleted = await _repository.Contacts.ExistsSoftDeletedByEmail(
                "missing-soft-check@test.com",
                CancellationToken.None
            );

            Assert.Multiple(() =>
            {
                Assert.That(activeId, Is.GreaterThan(0));
                Assert.That(activeExistsAsDeleted, Is.False);
                Assert.That(deletedExistsAsDeleted, Is.True);
                Assert.That(missingExistsAsDeleted, Is.False);
            });
        }
    }
}
