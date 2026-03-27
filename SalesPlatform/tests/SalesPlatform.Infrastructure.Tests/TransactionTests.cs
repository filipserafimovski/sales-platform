using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Domain.Entities;
using SalesPlatform.Domain.Enums;
using SalesPlatform.Infrastructure.Data;
using SalesPlatform.Infrastructure.Data.Repositories;

namespace SalesPlatform.Infrastructure.Tests
{
    [TestFixture]
    [NonParallelizable]
    public class TransactionTests
    {
        private DbConnectionFactory _factory = null!;
        private IUnitOfWork _unitOfWork = null!;

        private Repository _repository = null!;

        private long _employeeId;
        private long _companyId;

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
        }

        [TearDown]
        public async Task TearDown()
        {
            // FK-safe teardown
            var sql = """
                SET FOREIGN_KEY_CHECKS=0;
                TRUNCATE TABLE sales_Leads;
                TRUNCATE TABLE sales_Contacts;
                TRUNCATE TABLE operations_Companies;
                TRUNCATE TABLE operations_Employees;
                TRUNCATE TABLE sales_NoCallList;
                SET FOREIGN_KEY_CHECKS=1;
                """;

            await using var db = await _factory.OpenConnectionAsync();
            await using var cmd = db.CreateCommand(sql);
            await cmd.ExecuteNonQueryAsync();

            await _unitOfWork.DisposeAsync();
        }

        [Test]
        public async Task CreateLeadHandler_FullFlow_CommitsSuccessfully()
        {
            await _unitOfWork.BeginTransactionAsync(CancellationToken.None);

            var contactId = await _repository.Contacts.Create(
                new Contact
                {
                    CompanyId = _companyId,
                    Name = "Alice",
                    Email = "alice@test.com",
                    Phone = "555-1234",
                    CreatedBy = _employeeId,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );

            await _repository.NoCallList.AddContactEntry(
                contactId,
                "Lead created",
                _employeeId,
                CancellationToken.None
            );

            var lead = new Lead
            {
                ContactId = contactId,
                SalesRepId = _employeeId,
                Status = LeadStatus.Contacted,
                CreatedAt = DateTime.UtcNow,
            };
            var leadId = await _repository.Leads.Create(lead, CancellationToken.None);

            await _unitOfWork.CommitAsync(CancellationToken.None);

            // Verify all were persisted
            var fetchedLead = await _repository.Leads.GetById(leadId, CancellationToken.None);
            var fetchedContact = await _repository.Contacts.GetById(
                contactId,
                CancellationToken.None
            );
            var nclEntry = await _repository.NoCallList.GetByContactId(
                contactId,
                CancellationToken.None
            );

            Assert.Multiple(() =>
            {
                Assert.That(fetchedLead, Is.Not.Null);
                Assert.That(fetchedContact, Is.Not.Null);
                Assert.That(nclEntry, Is.Not.Null);
            });
        }

        [Test]
        public async Task CreateLeadHandler_FullFlow_RollsBackOnError()
        {
            await _unitOfWork.BeginTransactionAsync(CancellationToken.None);

            long contactId = 0;
            long leadId = 0;

            try
            {
                contactId = await _repository.Contacts.Create(
                    new Contact
                    {
                        CompanyId = _companyId,
                        Name = "Bob",
                        Email = "bob@test.com",
                        Phone = "555-5678",
                        CreatedBy = _employeeId,
                        CreatedAt = DateTime.UtcNow,
                    },
                    CancellationToken.None
                );

                // Step 2: Add NoCallList entry but throw to simulate failure
                throw new InvalidOperationException("Simulated failure");
            }
            catch
            {
                await _unitOfWork.RollbackAsync();
            }

            // Verify nothing persisted
            var fetchedLead = await _repository.Leads.GetById(leadId, CancellationToken.None);
            var fetchedContact = await _repository.Contacts.GetById(
                contactId,
                CancellationToken.None
            );
            var nclEntry = await _repository.NoCallList.GetByContactId(
                contactId,
                CancellationToken.None
            );

            Assert.Multiple(() =>
            {
                Assert.That(fetchedLead, Is.Null);
                Assert.That(fetchedContact, Is.Null);
                Assert.That(nclEntry, Is.Null);
            });
        }
    }
}
