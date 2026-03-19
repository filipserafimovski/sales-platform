using Microsoft.Extensions.Logging.Abstractions;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Analytics.Commands;
using SalesPlatform.Application.Analytics.Handlers;
using SalesPlatform.Application.Common;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Application.FollowUps.Commands;
using SalesPlatform.Application.FollowUps.Handlers;
using SalesPlatform.Application.Leads.Commands;
using SalesPlatform.Application.Leads.Handlers;
using SalesPlatform.Application.Orders.Commands;
using SalesPlatform.Application.Orders.Handlers;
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
        private AnalyticsRepository _analyticsRepository = null!;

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
            _analyticsRepository = new AnalyticsRepository(UnitOfWork);

            _employeeId = await _employeesRepo.Create(
                new Employee
                {
                    Name = "SalesRep Test",
                    Role = EmployeeRole.SalesRep,
                    Email = "rep@test.com",
                    PasswordHash = string.Empty,
                    CreatedAt = DateTime.UtcNow,
                }
            );
        }

        [Test]
        public async Task LeadCreation_CompanyAndContactExist_AddsLeadAndAddsContactToNCL()
        {
            var companyId = await _companiesRepo.Create(
                new Company
                {
                    Name = "Test Company",
                    Industry = CompanyIndustry.Tech,
                    CreatedAt = DateTime.UtcNow,
                }
            );

            var contactId = await _contactsRepo.Create(
                new Contact
                {
                    Name = "Contact Test",
                    Email = "contact@test.com",
                    Phone = "123456",
                    CompanyId = companyId,
                    CreatedBy = _employeeId,
                    CreatedAt = DateTime.UtcNow,
                }
            );

            var createLeadHandler = new CreateLeadHandler(
                NullLogger<CreateLeadHandler>.Instance,
                new CurrentUserMock(_employeeId, EmployeeRole.SalesRep),
                UnitOfWork,
                _leadsRepo,
                _contactsRepo,
                _companiesRepo,
                _nclRepo
            );

            var leadId = await createLeadHandler.Handle(
                new CreateLeadCommand(
                    "Contact Test",
                    "contact@test.com",
                    "123456",
                    "Test Company",
                    CompanyIndustry.Tech
                )
            );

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
            var leadId = await CreateLead();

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
            var leadId = await CreateLead();

            // Step 2: Create initial follow-up
            var initialFollowUp = new FollowUp
            {
                LeadId = leadId,
                AssignedTo = _employeeId,
                DueAt = DateTime.UtcNow.AddDays(1),
                Notes = "Initial follow-up",
                CreatedAt = DateTime.UtcNow,
            };
            var followUpId = await _followUpsRepo.Create(initialFollowUp);

            // Step 3: Complete follow-up with NotReady -> Qualified
            var markHandler = CreateMarkFollowUpHandler();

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
                Assert.That(
                    followUps,
                    Has.Count.EqualTo(2),
                    "A new follow-up should have been created"
                );
            });
        }

        [Test]
        public async Task CompletingFollowUp_Bought_UpdatesLeadToWon()
        {
            // Lead + initial follow-up
            var leadId = await CreateLead();

            var followUpId = await _followUpsRepo.Create(
                new FollowUp
                {
                    LeadId = leadId,
                    AssignedTo = _employeeId,
                    DueAt = DateTime.UtcNow.AddDays(1),
                    Notes = "Final follow-up",
                    CreatedAt = DateTime.UtcNow,
                }
            );

            var markHandler = CreateMarkFollowUpHandler();

            await markHandler.Handle(
                new MarkFollowUpCompletedCommand(
                    followUpId,
                    DateTime.UtcNow,
                    FollowUpCompletionResult.Bought
                )
            );

            var lead = await _leadsRepo.GetById(leadId);

            Assert.That(lead!.Status, Is.EqualTo(LeadStatus.Won));
        }

        [Test]
        public async Task CompletingFollowUp_Declined_UpdatesLeadToLost()
        {
            var leadId = await CreateLead();

            var followUpId = await _followUpsRepo.Create(
                new FollowUp
                {
                    LeadId = leadId,
                    AssignedTo = _employeeId,
                    DueAt = DateTime.UtcNow.AddDays(1),
                    Notes = "Final follow-up",
                    CreatedAt = DateTime.UtcNow,
                }
            );

            var markHandler = CreateMarkFollowUpHandler();

            await markHandler.Handle(
                new MarkFollowUpCompletedCommand(
                    followUpId,
                    DateTime.UtcNow,
                    FollowUpCompletionResult.Declined
                )
            );

            var lead = await _leadsRepo.GetById(leadId);

            Assert.That(lead!.Status, Is.EqualTo(LeadStatus.Lost));
        }

        [Test]
        public async Task CompletingFollowUp_UpdatesLastContactedAndExpiresAt()
        {
            var leadId = await CreateLead();
            var lead = await _leadsRepo.GetById(leadId);

            var followUpId = await _followUpsRepo.Create(
                new FollowUp
                {
                    LeadId = leadId,
                    AssignedTo = _employeeId,
                    DueAt = DateTime.UtcNow.AddDays(1),
                    Notes = "Follow-up notes",
                    CreatedAt = DateTime.UtcNow,
                }
            );

            var now = DateTime.UtcNow;

            var markHandler = CreateMarkFollowUpHandler();

            await markHandler.Handle(
                new MarkFollowUpCompletedCommand(
                    followUpId,
                    now,
                    FollowUpCompletionResult.NotReady,
                    now.AddDays(2),
                    "Next follow-up"
                )
            );

            var contact = await _contactsRepo.GetById(lead!.ContactId);
            var ncl = await _nclRepo.GetByContactId(lead.ContactId);

            Assert.Multiple(() =>
            {
                Assert.That(
                    contact!.LastContactedOn,
                    Is.EqualTo(now).Within(TimeSpan.FromSeconds(1))
                );
                Assert.That(
                    ncl!.ExpiresAt,
                    Is.EqualTo(now.AddDays(30)).Within(TimeSpan.FromSeconds(1))
                );
            });
        }

        [Test]
        public async Task CreatingOrderAfterLeadWon_Works()
        {
            // Lead already Won
            var leadId = await CreateLead();
            await _leadsRepo.UpdateStatus(leadId, LeadStatus.Won);

            var createOrderHandler = new CreateOrderHandler(
                NullLogger<CreateOrderHandler>.Instance,
                new CurrentUserMock(_employeeId, EmployeeRole.SalesRep),
                _ordersRepo,
                _leadsRepo
            );

            var orderId = await createOrderHandler.Handle(new CreateOrderCommand(leadId));
            var order = await _ordersRepo.GetDtoById(orderId);

            Assert.That(order, Is.Not.Null);
            Assert.That(order!.LeadName, Is.EqualTo("Contact Test"));
        }

        [Test]
        public async Task CreatingOrderBeforeLeadWon_Throws()
        {
            // Lead already Won
            var leadId = await CreateLead();

            var createOrderHandler = new CreateOrderHandler(
                NullLogger<CreateOrderHandler>.Instance,
                new CurrentUserMock(_employeeId, EmployeeRole.SalesRep),
                _ordersRepo,
                _leadsRepo
            );

            Assert.ThrowsAsync<InvalidOperationException>(async () =>
                await createOrderHandler.Handle(new CreateOrderCommand(leadId))
            );

            // Verify no order was created
            var orders = await _ordersRepo.GetAll();
            Assert.That(orders, Is.Empty);
        }

        [Test]
        public async Task LeadCreation_Throws_WhenContactOnNoCallList()
        {
            // Step 1: Ensure company and contat added beforehand
            var companyId = await _companiesRepo.Create(
                new Company
                {
                    Name = "Test Company",
                    Industry = CompanyIndustry.Tech,
                    CreatedAt = DateTime.UtcNow,
                }
            );

            var contactId = await _contactsRepo.Create(
                new Contact
                {
                    Name = "Contact Test",
                    Email = "contact@test.com",
                    Phone = "123456",
                    CompanyId = companyId,
                    CreatedBy = _employeeId,
                    CreatedAt = DateTime.UtcNow,
                }
            );

            // Step 2: Add contact to NCL manually
            await _nclRepo.AddContactEntry(contactId, "Test NCL", _employeeId);

            Assert.ThrowsAsync<InvalidOperationException>(async () =>
            {
                await CreateLead();
            });
        }

        [Test]
        public async Task FollowUpCanBeAssignedToManager()
        {
            // Create manager
            var managerId = await _employeesRepo.Create(
                new Employee
                {
                    Name = "Manager Test",
                    Role = EmployeeRole.SalesManager,
                    Email = "manager@test.com",
                    PasswordHash = "",
                    CreatedAt = DateTime.UtcNow,
                }
            );

            // Lead
            var leadId = await CreateLead();

            // Create follow-up assigned to manager
            var followUpId = await _followUpsRepo.Create(
                new FollowUp
                {
                    LeadId = leadId,
                    AssignedTo = managerId,
                    DueAt = DateTime.UtcNow.AddDays(1),
                    Notes = "Manager follow-up",
                    CreatedAt = DateTime.UtcNow,
                }
            );

            var followUp = await _followUpsRepo.GetById(followUpId);
            Assert.That(followUp!.AssignedTo, Is.EqualTo(managerId));
        }

        [Test]
        public async Task CompletingFollowUp_Throws_WhenLeadAlreadyClosed()
        {
            var leadId = await CreateLead();
            await _leadsRepo.UpdateStatus(leadId, LeadStatus.Won);

            var followUpId = await _followUpsRepo.Create(
                new FollowUp
                {
                    LeadId = leadId,
                    AssignedTo = _employeeId,
                    DueAt = DateTime.UtcNow.AddDays(1),
                    Notes = "Follow-up notes 123",
                    CreatedAt = DateTime.UtcNow,
                }
            );

            var markHandler = CreateMarkFollowUpHandler();

            Assert.ThrowsAsync<InvalidOperationException>(async () =>
            {
                await markHandler.Handle(
                    new MarkFollowUpCompletedCommand(
                        followUpId,
                        DateTime.UtcNow,
                        FollowUpCompletionResult.Bought
                    )
                );
            });
        }

        [Test]
        public async Task CompletingFollowUp_RollsBackOnFailure()
        {
            var leadId = await CreateLead();

            var followUpId = await _followUpsRepo.Create(
                new FollowUp
                {
                    LeadId = leadId,
                    AssignedTo = _employeeId,
                    DueAt = DateTime.UtcNow.AddDays(1),
                    Notes = "Follow-up",
                    CreatedAt = DateTime.UtcNow,
                }
            );

            var markHandler = CreateMarkFollowUpHandler();

            Assert.ThrowsAsync<NotImplementedException>(async () =>
            {
                // Handle faulty command to simulate failure
                await markHandler.Handle(
                    new MarkFollowUpCompletedCommand(
                        followUpId,
                        DateTime.UtcNow.AddDays(1),
                        (FollowUpCompletionResult)99 // Invalid -> NotImplementedException
                    )
                );
            });

            var followUp = await _followUpsRepo.GetById(followUpId);
            var lead = await _leadsRepo.GetById(leadId);
            var contact = await _contactsRepo.GetById(lead!.ContactId);
            Assert.Multiple(() =>
            {
                Assert.That(
                    followUp!.CompletedAt,
                    Is.Null,
                    "Transaction should rollback follow-up update"
                );

                Assert.That(
                    lead.Status,
                    Is.EqualTo(LeadStatus.Contacted),
                    "Lead status should not change due to rollback"
                );

                Assert.That(
                    contact!.LastContactedOn,
                    Is.EqualTo(DateTime.UtcNow).Within(TimeSpan.FromSeconds(1)),
                    "Contact lastContactedOn should not change due to rollback"
                );
            });
        }

        [Test]
        public async Task LeadCreation_SetsExpiresAt30DaysFromNow()
        {
            var leadId = await CreateLead();
            var lead = await _leadsRepo.GetById(leadId);

            var ncl = await _nclRepo.GetByContactId(lead!.ContactId);
            Assert.That(
                ncl!.ExpiresAt,
                Is.EqualTo(DateTime.UtcNow.AddDays(30)).Within(TimeSpan.FromSeconds(5))
            );
        }

        [Test]
        public async Task CompletingFollowUp_QualifiedWithoutNewFollowUp_Throws()
        {
            var createLeadHandler = new CreateLeadHandler(
                NullLogger<CreateLeadHandler>.Instance,
                new CurrentUserMock(_employeeId, EmployeeRole.SalesRep),
                UnitOfWork,
                _leadsRepo,
                _contactsRepo,
                _companiesRepo,
                _nclRepo
            );
            var leadId = await createLeadHandler.Handle(
                new CreateLeadCommand(
                    "Contact Test",
                    "contact@test.com",
                    "123456",
                    "Test Company",
                    CompanyIndustry.Tech
                )
            );

            var followUpId = await _followUpsRepo.Create(
                new FollowUp
                {
                    LeadId = leadId,
                    AssignedTo = _employeeId,
                    DueAt = DateTime.UtcNow.AddDays(1),
                    Notes = "Follow-up",
                    CreatedAt = DateTime.UtcNow,
                }
            );

            var markHandler = CreateMarkFollowUpHandler();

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

        [Test]
        public async Task CompletingFollowUp_Twice_Throws()
        {
            var leadId = await CreateLead();

            var followUpId = await _followUpsRepo.Create(
                new FollowUp
                {
                    LeadId = leadId,
                    AssignedTo = _employeeId,
                    DueAt = DateTime.UtcNow.AddDays(1),
                    Notes = "Follow-up",
                    CreatedAt = DateTime.UtcNow,
                }
            );

            var handler = CreateMarkFollowUpHandler();

            await handler.Handle(
                new MarkFollowUpCompletedCommand(
                    followUpId,
                    DateTime.UtcNow,
                    FollowUpCompletionResult.Bought
                )
            );

            Assert.ThrowsAsync<InvalidOperationException>(async () =>
                await handler.Handle(
                    new MarkFollowUpCompletedCommand(
                        followUpId,
                        DateTime.UtcNow,
                        FollowUpCompletionResult.Bought
                    )
                )
            );
        }

        [Test]
        public async Task CreatingOrder_TwiceForSameLead_Throws()
        {
            var leadId = await CreateLead();
            await _leadsRepo.UpdateStatus(leadId, LeadStatus.Won);

            var handler = new CreateOrderHandler(
                NullLogger<CreateOrderHandler>.Instance,
                new CurrentUserMock(_employeeId, EmployeeRole.SalesRep),
                _ordersRepo,
                _leadsRepo
            );

            await handler.Handle(new CreateOrderCommand(leadId));

            Assert.ThrowsAsync<InvalidOperationException>(async () =>
                await handler.Handle(new CreateOrderCommand(leadId))
            );
        }

        [Test]
        public async Task CompletingFollowUp_AssignedToOtherRep_Throws()
        {
            var otherRep = await _employeesRepo.Create(
                new Employee
                {
                    Name = "Other Rep",
                    Role = EmployeeRole.SalesRep,
                    Email = "other@test.com",
                    PasswordHash = "",
                    CreatedAt = DateTime.UtcNow,
                }
            );

            var leadId = await CreateLead();

            var followUpId = await _followUpsRepo.Create(
                new FollowUp
                {
                    LeadId = leadId,
                    AssignedTo = otherRep,
                    DueAt = DateTime.UtcNow.AddDays(1),
                    Notes = "Other rep follow-up",
                    CreatedAt = DateTime.UtcNow,
                }
            );

            var handler = CreateMarkFollowUpHandler();

            Assert.ThrowsAsync<ForbiddenException>(async () =>
                await handler.Handle(
                    new MarkFollowUpCompletedCommand(
                        followUpId,
                        DateTime.UtcNow,
                        FollowUpCompletionResult.Bought
                    )
                )
            );
        }

        [Test]
        public async Task ClearInactiveLeads_UpdatesOnlyInactiveLeads()
        {
            var now = DateTime.UtcNow;

            var companyId = await _companiesRepo.Create(
                new Company
                {
                    Name = "Test Co",
                    Industry = CompanyIndustry.Tech,
                    CreatedAt = now,
                }
            );

            var contactId = await _contactsRepo.Create(
                new Contact
                {
                    Name = "Test Contact",
                    Email = "test@test.com",
                    Phone = "123",
                    CompanyId = companyId,
                    CreatedBy = _employeeId,
                    CreatedAt = now,
                }
            );

            // 1. Old inactive lead (should become Lost)
            var oldLeadId = await _leadsRepo.Create(
                new Lead
                {
                    ContactId = contactId,
                    SalesRepId = _employeeId,
                    Status = LeadStatus.Contacted,
                    CreatedAt = now.AddDays(-30),
                }
            );

            var followUp1Id = await _followUpsRepo.Create(
                new FollowUp { LeadId = oldLeadId, AssignedTo = _employeeId }
            );

            await _followUpsRepo.MarkCompleted(followUp1Id, now.AddDays(-10)); // older than cutoff (7 days)

            // 2. Active lead(should stay unchanged)
            var activeLeadId = await _leadsRepo.Create(
                new Lead
                {
                    ContactId = contactId,
                    SalesRepId = _employeeId,
                    Status = LeadStatus.Contacted,
                    CreatedAt = now.AddDays(-5),
                }
            );

            var followUp2Id = await _followUpsRepo.Create(
                new FollowUp { LeadId = activeLeadId, AssignedTo = _employeeId }
            );

            await _followUpsRepo.MarkCompleted(followUp2Id, now.AddDays(-1)); // recent

            // 3. No followUps (should become Lost)
            var noActivityLeadId = await _leadsRepo.Create(
                new Lead
                {
                    ContactId = contactId,
                    SalesRepId = _employeeId,
                    Status = LeadStatus.Qualified,
                    CreatedAt = now.AddDays(-20),
                }
            );

            var handler = new ClearInactiveLeadsHandler(
                NullLogger<ClearInactiveLeadsHandler>.Instance,
                _leadsRepo
            );
            await handler.Handle(new ClearInactiveLeadsCommand());

            var oldLead = await _leadsRepo.GetById(oldLeadId);
            var activeLead = await _leadsRepo.GetById(activeLeadId);
            var noActivityLead = await _leadsRepo.GetById(noActivityLeadId);

            Assert.Multiple(() =>
            {
                Assert.That(
                    oldLead!.Status,
                    Is.EqualTo(LeadStatus.Lost),
                    "Old inactive lead should be Lost"
                );
                Assert.That(
                    activeLead!.Status,
                    Is.Not.EqualTo(LeadStatus.Lost),
                    "Active lead should NOT be Lost"
                );
                Assert.That(
                    noActivityLead!.Status,
                    Is.EqualTo(LeadStatus.Lost),
                    "No-activity lead should be Lost"
                );
            });
        }

        [Test]
        public async Task GenerateActivityReportQuery_ReturnsCorrectActivities()
        {
            var now = DateTime.UtcNow;

            // Pitch
            var companyId = await _companiesRepo.Create(
                new Company
                {
                    Name = "Test Company",
                    Industry = CompanyIndustry.Tech,
                    CreatedAt = now.AddDays(-10),
                }
            );
            var contactId = await _contactsRepo.Create(
                new Contact
                {
                    Name = "John Doe",
                    Email = "john@test.com",
                    Phone = "123456",
                    CompanyId = companyId,
                    CreatedBy = _employeeId,
                    CreatedAt = now.AddDays(-10),
                }
            );
            var leadId = await _leadsRepo.Create(
                new Lead
                {
                    ContactId = contactId,
                    SalesRepId = _employeeId,
                    Status = LeadStatus.Contacted,
                    CreatedAt = now.AddDays(-9),
                }
            );

            // FollowUps
            var followUp1 = await _followUpsRepo.Create(
                new FollowUp { LeadId = leadId, AssignedTo = _employeeId }
            );

            await _followUpsRepo.MarkCompleted(followUp1, now.AddDays(-7));

            var followUp2 = await _followUpsRepo.Create(
                new FollowUp
                {
                    LeadId = leadId,
                    AssignedTo = _employeeId,
                    CompletedAt = now.AddDays(-5),
                }
            );

            await _followUpsRepo.MarkCompleted(followUp2, now.AddDays(-5));

            // Close
            await _ordersRepo.Create(
                new Order
                {
                    LeadId = leadId,
                    SalesRepId = _employeeId,
                    TotalAmount = 1000,
                    CreatedAt = now.AddDays(-3),
                }
            );

            var activities = await _analyticsRepository.GetActivityReport(
                _employeeId,
                now.AddDays(-15),
                now
            );

            Assert.That(activities, Is.Not.Null);
            Assert.That(activities, Has.Count.EqualTo(4));

            Assert.Multiple(() =>
            {
                Assert.That(activities.Any(a => a.ActivityType == "Pitch"), Is.True);

                Assert.That(activities.Count(a => a.ActivityType == "FollowUp"), Is.EqualTo(2));

                Assert.That(activities.Any(a => a.ActivityType == "Close"), Is.True);

                Assert.That(activities.All(a => a.LeadName == "John Doe"), Is.True);
                Assert.That(activities.All(a => a.LeadEmail == "john@test.com"), Is.True);

                Assert.That(activities.Select(r => r.DateTime), Is.Ordered);
            });
        }

        [Test]
        public async Task UpdateLeaderboard_PopulatesQuarterlyLeaderboardCorrectly()
        {
            var (start, _) = DateHelpers.GetCurrentQuarter();

            // Employees
            var employee1 = await _employeesRepo.Create(
                new Employee
                {
                    Name = "Rep 1",
                    Email = "rep1@test.com",
                    PasswordHash = "x",
                    Role = EmployeeRole.SalesRep,
                    CreatedAt = DateTime.UtcNow,
                }
            );

            var employee2 = await _employeesRepo.Create(
                new Employee
                {
                    Name = "Rep 2",
                    Email = "rep2@test.com",
                    PasswordHash = "x",
                    Role = EmployeeRole.SalesRep,
                    CreatedAt = DateTime.UtcNow,
                }
            );

            // Leads
            var companyId = await _companiesRepo.Create(
                new Company
                {
                    Name = "Test Company",
                    Industry = CompanyIndustry.Tech,
                    CreatedAt = start.AddDays(10),
                }
            );

            var contact1 = await _contactsRepo.Create(
                new Contact
                {
                    Name = "John Doe",
                    Email = "john.doe@test.com",
                    Phone = "123456",
                    CompanyId = companyId,
                    CreatedBy = employee1,
                    CreatedAt = start.AddDays(10),
                }
            );
            var lead1 = await _leadsRepo.Create(
                new Lead
                {
                    ContactId = contact1,
                    SalesRepId = employee1,
                    Status = LeadStatus.Contacted,
                    CreatedAt = start.AddDays(10),
                }
            );

            var contact2 = await _contactsRepo.Create(
                new Contact
                {
                    Name = "John Wick",
                    Email = "john.wick@test.com",
                    Phone = "123456",
                    CompanyId = companyId,
                    CreatedBy = employee2,
                    CreatedAt = start.AddDays(11),
                }
            );
            var lead2 = await _leadsRepo.Create(
                new Lead
                {
                    ContactId = contact2,
                    SalesRepId = employee2,
                    Status = LeadStatus.Contacted,
                    CreatedAt = start.AddDays(11),
                }
            );

            var contact3 = await _contactsRepo.Create(
                new Contact
                {
                    Name = "John Blaze",
                    Email = "john.blaze@test.com",
                    Phone = "123456",
                    CompanyId = companyId,
                    CreatedBy = employee2,
                    CreatedAt = start.AddDays(11),
                }
            );
            var lead3 = await _leadsRepo.Create(
                new Lead
                {
                    ContactId = contact3,
                    SalesRepId = employee2,
                    Status = LeadStatus.Contacted,
                    CreatedAt = start.AddDays(11),
                }
            );

            // Orders for employee 1
            await _ordersRepo.Create(
                new Order
                {
                    SalesRepId = employee1,
                    LeadId = lead1,
                    TotalAmount = 100,
                    CreatedAt = start.AddDays(35),
                }
            );

            // Orders for employee 2
            await _ordersRepo.Create(
                new Order
                {
                    SalesRepId = employee2,
                    LeadId = lead2,
                    TotalAmount = 300,
                    CreatedAt = start.AddDays(30),
                }
            );
            await _ordersRepo.Create(
                new Order
                {
                    SalesRepId = employee2,
                    LeadId = lead3,
                    TotalAmount = 200,
                    CreatedAt = start.AddDays(30),
                }
            );

            var handler = new UpdateLeaderboardHandler(
                NullLogger<UpdateLeaderboardHandler>.Instance,
                _analyticsRepository
            );
            await handler.Handle(new UpdateLeaderboardCommand());

            var results = await _analyticsRepository.GetLeaderboardRows(start);
            var rep1 = results.Single(r => r.EmployeeId == employee1);
            var rep2 = results.Single(r => r.EmployeeId == employee2);

            Assert.Multiple(() =>
            {
                Assert.That(results, Has.Count.EqualTo(2));
                Assert.That(rep1.Revenue, Is.EqualTo(100));
                Assert.That(rep2.Revenue, Is.EqualTo(500));
            });
        }

        private CreateLeadHandler CreateLeadHandler()
        {
            return new CreateLeadHandler(
                NullLogger<CreateLeadHandler>.Instance,
                new CurrentUserMock(_employeeId, EmployeeRole.SalesRep),
                UnitOfWork,
                _leadsRepo,
                _contactsRepo,
                _companiesRepo,
                _nclRepo
            );
        }

        private MarkFollowUpCompletedHandler CreateMarkFollowUpHandler()
        {
            return new MarkFollowUpCompletedHandler(
                NullLogger<MarkFollowUpCompletedHandler>.Instance,
                new CurrentUserMock(_employeeId, EmployeeRole.SalesRep),
                UnitOfWork,
                _followUpsRepo,
                _leadsRepo,
                _contactsRepo,
                _nclRepo
            );
        }

        private async Task<long> CreateLead()
        {
            return await CreateLeadHandler()
                .Handle(
                    new CreateLeadCommand(
                        "Contact Test",
                        "contact@test.com",
                        "123456",
                        "Test Company",
                        CompanyIndustry.Tech
                    )
                );
        }
    }

    // Mock ICurrentUser for testing
    public class CurrentUserMock(long employeeId, EmployeeRole role) : ICurrentUser
    {
        public long EmployeeId { get; } = employeeId;
        public EmployeeRole Role { get; } = role;
    }
}
