using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Lead.Commands;
using SalesPlatform.Application.Lead.Handlers;
using SalesPlatform.Application.FollowUp.Commands;
using SalesPlatform.Application.FollowUp.Handlers;
using SalesPlatform.Application.Order.Commands;
using SalesPlatform.Application.Order.Handlers;
using SalesPlatform.Domain.Entities;
using SalesPlatform.Domain.Enums;
using SalesPlatform.Infrastructure.Data.Repositories;

namespace SalesPlatform.Integration.Tests.Workflows
{
    [TestFixture]
    [NonParallelizable]
    public class LeadAndFollowUpWorkflowTests : Helpers.BaseIntegrationTest
    {
        private long _employeeId;

        private EmployeeRepository _employeesRepo = null!;
        private CompanyRepository _companiesRepo = null!;
        private ContactRepository _contactsRepo = null!;
        private LeadRepository _leadsRepo = null!;
        private FollowUpRepository _followUpsRepo = null!;
        private OrderRepository _ordersRepo = null!;
        private NoCallListRepository _nclRepo = null!;

        [SetUp]
        public async Task SeedData()
        {
            _employeesRepo = new EmployeeRepository(UnitOfWork);
            _companiesRepo = new CompanyRepository(UnitOfWork);
            _contactsRepo = new ContactRepository(UnitOfWork);
            _leadsRepo = new LeadRepository(UnitOfWork);
            _followUpsRepo = new FollowUpRepository(UnitOfWork);
            _ordersRepo = new OrderRepository(UnitOfWork);
            _nclRepo = new NoCallListRepository(UnitOfWork);

            _employeeId = await _employeesRepo.Create(new Employee
            {
                Name = "SalesRep Test",
                Role = EmployeeRole.SalesRep,
                Email = "rep@test.com",
                PasswordHash = string.Empty,
                CreatedAt = DateTime.UtcNow
            });
        }

        [Test]
        public async Task LeadCreation_CompanyAndContactExist_AddsLeadAndAddsContactToNCL()
        {
            var companyId = await _companiesRepo.Create(new Company
            {
                Name = "Test Company",
                Industry = CompanyIndustry.Tech,
                CreatedAt = DateTime.UtcNow
            });

            var contactId = await _contactsRepo.Create(new Contact
            {
                Name = "Contact Test",
                Email = "contact@test.com",
                Phone = "123456",
                CompanyId = companyId,
                CreatedBy = _employeeId,
                CreatedAt = DateTime.UtcNow
            });
            
            var createLeadHandler = new CreateLeadHandler(
                new CurrentUserMock(_employeeId, EmployeeRole.SalesRep),
                UnitOfWork,
                _leadsRepo,
                _contactsRepo,
                _companiesRepo,
                _nclRepo
            );

            var leadId = await createLeadHandler.Handle(new CreateLeadCommand(
                "Contact Test",
                "contact@test.com",
                "123456",
                "Test Company",
                CompanyIndustry.Tech
            ));

            var lead = await _leadsRepo.GetById(leadId);
            var ncl = await _nclRepo.GetByContactId(contactId);

            Assert.Multiple(() =>
            {
                Assert.That(lead, Is.Not.Null);
                Assert.That(lead!.ContactId, Is.EqualTo(contactId));
                Assert.That(ncl, Is.Not.Null, "Contact should be added to NCL upon lead creation");
            });
        }
        
        [Test]
        public async Task LeadCreation_CompanyAndContactDoNotExist_AddsCompanyContactLeadNcl()
        {
            var createLeadHandler = new CreateLeadHandler(
                new CurrentUserMock(_employeeId, EmployeeRole.SalesRep),
                UnitOfWork,
                _leadsRepo,
                _contactsRepo,
                _companiesRepo,
                _nclRepo
            );

            var command = new CreateLeadCommand(
                "Contact Test",
                "contact@test.com",
                "123456",
                "Test Company",
                CompanyIndustry.Tech
            );

            var leadId = await createLeadHandler.Handle(command);

            var lead = await _leadsRepo.GetById(leadId);
            var contact = await _contactsRepo.GetById(lead!.ContactId);
            var company = await _companiesRepo.GetById(contact!.CompanyId);
            var isOnNcl = await _nclRepo.IsContactBlocked(contact.Id);
            
            Assert.Multiple(() =>
            {
                Assert.That(lead, Is.Not.Null);
                Assert.That(contact, Is.Not.Null);
                Assert.That(company, Is.Not.Null);
                Assert.That(lead.ContactId, Is.EqualTo(contact.Id));
                Assert.That(contact.CompanyId, Is.EqualTo(company!.Id));
                Assert.That(company.Name, Is.EqualTo("Test Company"));
                Assert.That(company.Industry, Is.EqualTo(CompanyIndustry.Tech));
                Assert.That(contact.Name, Is.EqualTo("Contact Test"));
                Assert.That(isOnNcl, Is.True, "Contact should be added to NCL upon lead creation");
            });
        }

        [Test]
        public async Task CompletingFollowUp_CreatesNewFollowUpWhenQualified()
        {
            // Step 1: Create lead first
            var createLeadHandler = new CreateLeadHandler(
                new CurrentUserMock(_employeeId, EmployeeRole.SalesRep),
                UnitOfWork,
                _leadsRepo,
                _contactsRepo,
                _companiesRepo,
                _nclRepo
            );
            var leadId = await createLeadHandler.Handle(new CreateLeadCommand(
                "Contact Test",
                "contact@test.com",
                "123456",
                "Test Company",
                CompanyIndustry.Tech
            ));
        
            // Step 2: Create initial follow-up
            var initialFollowUp = new FollowUp
            {
                LeadId = leadId,
                AssignedTo = _employeeId,
                DueAt = DateTime.UtcNow.AddDays(1),
                Notes = "Initial follow-up",
                CreatedAt = DateTime.UtcNow
            };
            var followUpId = await _followUpsRepo.Create(initialFollowUp);
        
            // Step 3: Complete follow-up with NotReady -> Qualified
            var markHandler = new MarkFollowUpCompletedHandler(
                new CurrentUserMock(_employeeId, EmployeeRole.SalesRep),
                UnitOfWork,
                _followUpsRepo,
                _leadsRepo,
                _contactsRepo,
                _nclRepo
            );
        
            var command = new MarkFollowUpCompletedCommand(
                followUpId,
                DateTime.UtcNow,
                FollowUpCompletionResult.NotReady,
                DateTime.UtcNow.AddDays(2),
                "Second follow-up"
            );
        
            await markHandler.Handle(command);
        
            var lead = await _leadsRepo.GetById(leadId);
            var followUps = await _followUpsRepo.GetByLeadId(leadId);
        
            Assert.Multiple(() =>
            {
                Assert.That(lead!.Status, Is.EqualTo(LeadStatus.Qualified));
                Assert.That(followUps, Has.Count.EqualTo(2), "A new follow-up should have been created");
            });
        }
        
        [Test]
        public async Task CompletingFollowUp_Bought_UpdatesLeadToWon()
        {
            // Lead + initial follow-up
            var createLeadHandler = new CreateLeadHandler(
                new CurrentUserMock(_employeeId, EmployeeRole.SalesRep),
                UnitOfWork,
                _leadsRepo,
                _contactsRepo,
                _companiesRepo,
                _nclRepo
            );
            
            var leadId = await createLeadHandler.Handle(new CreateLeadCommand(
                "Contact Test",
                "contact@test.com",
                "123456",
                "Test Company",
                CompanyIndustry.Tech
            ));
        
            var followUpId = await _followUpsRepo.Create(new FollowUp
            {
                LeadId = leadId,
                AssignedTo = _employeeId,
                DueAt = DateTime.UtcNow.AddDays(1),
                Notes = "Final follow-up",
                CreatedAt = DateTime.UtcNow
            });
        
            var markHandler = new MarkFollowUpCompletedHandler(
                new CurrentUserMock(_employeeId, EmployeeRole.SalesRep),
                UnitOfWork,
                _followUpsRepo,
                _leadsRepo,
                _contactsRepo,
                _nclRepo
            );
        
            await markHandler.Handle(new MarkFollowUpCompletedCommand(
                followUpId,
                DateTime.UtcNow,
                FollowUpCompletionResult.Bought
            ));
        
            var lead = await _leadsRepo.GetById(leadId);
        
            Assert.That(lead!.Status, Is.EqualTo(LeadStatus.Won));
        }
        
        [Test]
        public async Task CompletingFollowUp_Declined_UpdatesLeadToLost()
        {
            var createLeadHandler = new CreateLeadHandler(
                new CurrentUserMock(_employeeId, EmployeeRole.SalesRep),
                UnitOfWork,
                _leadsRepo,
                _contactsRepo,
                _companiesRepo,
                _nclRepo
            );
            
            var leadId = await createLeadHandler.Handle(new CreateLeadCommand(
                "Contact Test",
                "contact@test.com",
                "123456",
                "Test Company",
                CompanyIndustry.Tech
            ));
        
            var followUpId = await _followUpsRepo.Create(new FollowUp
            {
                LeadId = leadId,
                AssignedTo = _employeeId,
                DueAt = DateTime.UtcNow.AddDays(1),
                Notes = "Final follow-up",
                CreatedAt = DateTime.UtcNow
            });
        
            var markHandler = new MarkFollowUpCompletedHandler(
                new CurrentUserMock(_employeeId, EmployeeRole.SalesRep),
                UnitOfWork,
                _followUpsRepo,
                _leadsRepo,
                _contactsRepo,
                _nclRepo
            );
        
            await markHandler.Handle(new MarkFollowUpCompletedCommand
            (
                followUpId,
                DateTime.UtcNow,
                FollowUpCompletionResult.Declined
            ));
        
            var lead = await _leadsRepo.GetById(leadId);
        
            Assert.That(lead!.Status, Is.EqualTo(LeadStatus.Lost));
        }
        
        [Test]
        public async Task CompletingFollowUp_UpdatesLastContactedAndExpiresAt()
        {
            var createLeadHandler = new CreateLeadHandler(
                new CurrentUserMock(_employeeId, EmployeeRole.SalesRep),
                UnitOfWork,
                _leadsRepo,
                _contactsRepo,
                _companiesRepo,
                _nclRepo
            );
            var leadId = await createLeadHandler.Handle(new CreateLeadCommand(
                "Contact Test",
                "contact@test.com",
                "123456",
                "Test Company",
                CompanyIndustry.Tech
            ));
            var lead = await _leadsRepo.GetById(leadId);
            
            var followUpId = await _followUpsRepo.Create(new FollowUp
            {
                LeadId = leadId,
                AssignedTo = _employeeId,
                DueAt = DateTime.UtcNow.AddDays(1),
                Notes = "Follow-up notes",
                CreatedAt = DateTime.UtcNow
            });
        
            var now = DateTime.UtcNow;
        
            var markHandler = new MarkFollowUpCompletedHandler(
                new CurrentUserMock(_employeeId, EmployeeRole.SalesRep),
                UnitOfWork,
                _followUpsRepo,
                _leadsRepo,
                _contactsRepo,
                _nclRepo
            );
        
            await markHandler.Handle(new MarkFollowUpCompletedCommand
            (
                followUpId,
                now,
                FollowUpCompletionResult.NotReady,
                now.AddDays(2),
                "Next follow-up"
            ));
        
            var contact = await _contactsRepo.GetById(lead!.ContactId);
            var ncl = await _nclRepo.GetByContactId(lead.ContactId);
        
            Assert.Multiple(() =>
            {
                Assert.That(contact!.LastContactedOn, Is.EqualTo(now).Within(TimeSpan.FromSeconds(1)));
                Assert.That(ncl!.ExpiresAt, Is.EqualTo(now.AddDays(30)).Within(TimeSpan.FromSeconds(1)));
            });
        }
        
        [Test]
        public async Task CreatingOrderAfterLeadWon_Works()
        {
            // Lead already Won
            var createLeadHandler = new CreateLeadHandler(
                new CurrentUserMock(_employeeId, EmployeeRole.SalesRep),
                UnitOfWork,
                _leadsRepo,
                _contactsRepo,
                _companiesRepo,
                _nclRepo
            );
            var leadId = await createLeadHandler.Handle(new CreateLeadCommand(
                "Contact Test",
                "contact@test.com",
                "123456",
                "Test Company",
                CompanyIndustry.Tech
            ));
            await _leadsRepo.UpdateStatus(leadId, LeadStatus.Won);
        
            var createOrderHandler = new CreateOrderHandler(
                new CurrentUserMock(_employeeId, EmployeeRole.SalesRep),
                _ordersRepo,
                _leadsRepo
            );
        
            var orderId = await createOrderHandler.Handle(new CreateOrderCommand(leadId, _employeeId));
            var order = await _ordersRepo.GetById(orderId);
        
            Assert.That(order, Is.Not.Null);
            Assert.That(order!.LeadId, Is.EqualTo(leadId));
        }
        
        [Test]
        public async Task CreatingOrderBeforeLeadWon_Throws()
        {
            // Lead already Won
            var createLeadHandler = new CreateLeadHandler(
                new CurrentUserMock(_employeeId, EmployeeRole.SalesRep),
                UnitOfWork,
                _leadsRepo,
                _contactsRepo,
                _companiesRepo,
                _nclRepo
            );
            var leadId = await createLeadHandler.Handle(new CreateLeadCommand(
                "Contact Test",
                "contact@test.com",
                "123456",
                "Test Company",
                CompanyIndustry.Tech
            ));
        
            var createOrderHandler = new CreateOrderHandler(
                new CurrentUserMock(_employeeId, EmployeeRole.SalesRep),
                _ordersRepo,
                _leadsRepo
            );

            Assert.ThrowsAsync<InvalidOperationException>(async () =>
                await createOrderHandler.Handle(new CreateOrderCommand(leadId, _employeeId))
            );

            // Verify no order was created
            var orders = await _ordersRepo.GetAll();
            Assert.That(orders, Is.Empty);
        }
        
        [Test]
        public async Task LeadCreation_Throws_WhenContactOnNoCallList()
        {
            // Step 1: Ensure company and contat added beforehand
            var companyId = await _companiesRepo.Create(new Company
            {
                Name = "Test Company",
                Industry = CompanyIndustry.Tech,
                CreatedAt = DateTime.UtcNow
            });

            var contactId = await _contactsRepo.Create(new Contact
            {
                Name = "Contact Test",
                Email = "contact@test.com",
                Phone = "123456",
                CompanyId = companyId,
                CreatedBy = _employeeId,
                CreatedAt = DateTime.UtcNow
            });

            
            // Step 2: Add contact to NCL manually
            await _nclRepo.AddContactEntry(contactId, "Test NCL", _employeeId);
        
            var createLeadHandler = new CreateLeadHandler(
                new CurrentUserMock(_employeeId, EmployeeRole.SalesRep),
                UnitOfWork,
                _leadsRepo,
                _contactsRepo,
                _companiesRepo,
                _nclRepo
            );
        
            var command = new CreateLeadCommand(
                "Contact Test",
                "contact@test.com",
                "123456",
                "Test Company",
                CompanyIndustry.Tech
            );
        
            Assert.ThrowsAsync<InvalidOperationException>(async () =>
            {
                await createLeadHandler.Handle(command);
            });
        }
        
        [Test]
        public async Task FollowUpCanBeAssignedToManager()
        {
            // Create manager
            var managerId = await _employeesRepo.Create(new Employee
            {
                Name = "Manager Test",
                Role = EmployeeRole.SalesManager,
                Email = "manager@test.com",
                PasswordHash = "",
                CreatedAt = DateTime.UtcNow
            });
        
            // Lead
            var companyId = await _companiesRepo.Create(new Company
            {
                Name = "Test Company",
                Industry = CompanyIndustry.Tech,
                CreatedAt = DateTime.UtcNow
            });
            
            var contactId = await _contactsRepo.Create(new Contact
            {
                Name = "Contact Test",
                Email = "contact@test.com",
                Phone = "123456",
                CompanyId = companyId,
                CreatedBy = _employeeId,
                CreatedAt = DateTime.UtcNow
            });
            
            var leadId = await _leadsRepo.Create(new Lead
            {
                ContactId = contactId,
                SalesRepId = _employeeId,
                Status = LeadStatus.Contacted,
                CreatedAt = DateTime.UtcNow
            });
        
            // Create follow-up assigned to manager
            var followUpId = await _followUpsRepo.Create(new FollowUp
            {
                LeadId = leadId,
                AssignedTo = managerId,
                DueAt = DateTime.UtcNow.AddDays(1),
                Notes = "Manager follow-up",
                CreatedAt = DateTime.UtcNow
            });
        
            var followUp = await _followUpsRepo.GetById(followUpId);
            Assert.That(followUp!.AssignedTo, Is.EqualTo(managerId));
        }
        
        [Test]
        public async Task CompletingFollowUp_Throws_WhenLeadAlreadyClosed()
        {
            var companyId = await _companiesRepo.Create(new Company
            {
                Name = "Test Company",
                Industry = CompanyIndustry.Tech,
                CreatedAt = DateTime.UtcNow
            });
            var contactId = await _contactsRepo.Create(new Contact
            {
                Name = "Contact Test",
                Email = "contact@test.com",
                Phone = "123456",
                CompanyId = companyId,
                CreatedBy = _employeeId,
                CreatedAt = DateTime.UtcNow
            });
            var leadId = await _leadsRepo.Create(new Lead
            {
                ContactId = contactId,
                SalesRepId = _employeeId,
                CreatedAt = DateTime.UtcNow
            });
            await _leadsRepo.UpdateStatus(leadId, LeadStatus.Won);

            var followUpId = await _followUpsRepo.Create(new FollowUp
            {
                LeadId = leadId,
                AssignedTo = _employeeId,
                DueAt = DateTime.UtcNow.AddDays(1),
                Notes = "Follow-up notes 123",
                CreatedAt = DateTime.UtcNow
            });
        
            var markHandler = new MarkFollowUpCompletedHandler(
                new CurrentUserMock(_employeeId, EmployeeRole.SalesRep),
                UnitOfWork,
                _followUpsRepo,
                _leadsRepo,
                _contactsRepo,
                _nclRepo
            );
        
            Assert.ThrowsAsync<InvalidOperationException>(async () =>
            {
                await markHandler.Handle(new MarkFollowUpCompletedCommand(
                    followUpId,
                    DateTime.UtcNow,
                    FollowUpCompletionResult.Bought
                ));
            });
        }
        
        [Test]
        public async Task CompletingFollowUp_RollsBackOnFailure()
        {
            var createLeadHandler = new CreateLeadHandler(
                new CurrentUserMock(_employeeId, EmployeeRole.SalesRep),
                UnitOfWork,
                _leadsRepo,
                _contactsRepo,
                _companiesRepo,
                _nclRepo
            );
            var leadId = await createLeadHandler.Handle(new CreateLeadCommand(
                "Contact Test",
                "contact@test.com",
                "123456",
                "Test Company",
                CompanyIndustry.Tech
            ));
        
            var followUpId = await _followUpsRepo.Create(new FollowUp
            {
                LeadId = leadId,
                AssignedTo = _employeeId,
                DueAt = DateTime.UtcNow.AddDays(1),
                Notes = "Follow-up",
                CreatedAt = DateTime.UtcNow
            });
        
            var markHandler = new MarkFollowUpCompletedHandler(
                new CurrentUserMock(_employeeId, EmployeeRole.SalesRep),
                UnitOfWork,
                _followUpsRepo,
                _leadsRepo,
                _contactsRepo,
                _nclRepo
            );
        
            Assert.ThrowsAsync<NotImplementedException>(async () =>
            {
                // Handle faulty command to simulate failure
                await markHandler.Handle(new MarkFollowUpCompletedCommand(
                    followUpId,
                    DateTime.UtcNow.AddDays(1),
                    (FollowUpCompletionResult)99 // Invalid -> NotImplementedException
                ));
            });
        
            var followUp = await _followUpsRepo.GetById(followUpId);
            var lead = await _leadsRepo.GetById(leadId);
            var contact = await _contactsRepo.GetById(lead!.ContactId);
            Assert.Multiple(() =>
            {
                Assert.That(
                    followUp!.CompletedAt, Is.Null,
                    "Transaction should rollback follow-up update"
                );
                
                Assert.That(
                    lead.Status, Is.EqualTo(LeadStatus.Contacted),
                    "Lead status should not change due to rollback"
                );
                
                Assert.That(
                    contact!.LastContactedOn, Is.EqualTo(DateTime.UtcNow).Within(TimeSpan.FromSeconds(1)),
                    "Contact lastContactedOn should not change due to rollback"
                );
            });
        }

        [Test]
        public async Task LeadCreation_SetsExpiresAt30DaysFromNow()
        {
            var createLeadHandler = new CreateLeadHandler(
                new CurrentUserMock(_employeeId, EmployeeRole.SalesRep),
                UnitOfWork,
                _leadsRepo,
                _contactsRepo,
                _companiesRepo,
                _nclRepo
            );
            var leadId = await createLeadHandler.Handle(new CreateLeadCommand(
                "Contact Test",
                "contact@test.com",
                "123456",
                "Test Company",
                CompanyIndustry.Tech
            ));
            var lead = await _leadsRepo.GetById(leadId);
        
            var ncl = await _nclRepo.GetByContactId(lead!.ContactId);
            Assert.That(ncl!.ExpiresAt, Is.EqualTo(DateTime.UtcNow.AddDays(30)).Within(TimeSpan.FromSeconds(5)));
        }
        
        [Test]
        public async Task CompletingFollowUp_QualifiedWithoutNewFollowUp_Throws()
        {
            var createLeadHandler = new CreateLeadHandler(
                new CurrentUserMock(_employeeId, EmployeeRole.SalesRep),
                UnitOfWork,
                _leadsRepo,
                _contactsRepo,
                _companiesRepo,
                _nclRepo
            );
            var leadId = await createLeadHandler.Handle(new CreateLeadCommand(
                "Contact Test",
                "contact@test.com",
                "123456",
                "Test Company",
                CompanyIndustry.Tech
            ));
            
            var followUpId = await _followUpsRepo.Create(new FollowUp
            {
                LeadId = leadId,
                AssignedTo = _employeeId,
                DueAt = DateTime.UtcNow.AddDays(1),
                Notes = "Follow-up",
                CreatedAt = DateTime.UtcNow
            });
        
            var markHandler = new MarkFollowUpCompletedHandler(
                new CurrentUserMock(_employeeId, EmployeeRole.SalesRep),
                UnitOfWork,
                _followUpsRepo,
                _leadsRepo,
                _contactsRepo,
                _nclRepo
            );

            var command = new MarkFollowUpCompletedCommand(
                followUpId,
                DateTime.UtcNow,
                FollowUpCompletionResult.NotReady // => Qualified
                // Missing NewFollowUpDueAt and Notes
            );
        
            Assert.ThrowsAsync<InvalidOperationException>(async () =>
            {
                await markHandler.Handle(command);
            });
        }
    }

    // Mock ICurrentUser for testing
    public class CurrentUserMock(long employeeId, EmployeeRole role) : ICurrentUser
    {
        public long EmployeeId { get; } = employeeId;
        public EmployeeRole Role { get; } = role;
    }
}