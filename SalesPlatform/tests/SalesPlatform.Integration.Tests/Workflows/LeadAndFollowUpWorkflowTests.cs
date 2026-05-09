using Microsoft.Extensions.Logging.Abstractions;
using SalesPlatform.Application.Abstractions.Auth;
using SalesPlatform.Application.Abstractions.BackgroundJobs;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Application.FollowUps.Commands;
using SalesPlatform.Application.Leads.Commands;
using SalesPlatform.Application.Leads.Handlers;
using SalesPlatform.Application.Orders.Commands;
using SalesPlatform.Application.Orders.Handlers;
using SalesPlatform.Domain.Entities;
using SalesPlatform.Domain.Enums;

namespace SalesPlatform.Integration.Tests.Workflows
{
    [TestFixture]
    [NonParallelizable]
    public class LeadAndFollowUpWorkflowTests : WorkflowTestBase
    {
        [Test]
        public async Task LeadCreation_CompanyAndContactExist_AddsLeadAndAddsContactToNCL()
        {
            var companyId = await Repo.Companies.Create(
                new Company
                {
                    Name = "Test Company",
                    Industry = CompanyIndustry.Tech,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );

            var contactId = await Repo.Contacts.Create(
                new Contact
                {
                    Name = "Contact Test",
                    Email = "contact@test.com",
                    Phone = "(555) 123-4567",
                    CompanyId = companyId,
                    CreatedBy = EmployeeId,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );

            var createLeadHandler = new CreateLeadHandler(
                NullLogger<CreateLeadHandler>.Instance,
                new CurrentUserMock(EmployeeId, EmployeeRole.SalesRep),
                UnitOfWork,
                Repo,
                new NoOpBackgroundJobScheduler()
            );

            var leadId = await createLeadHandler.Handle(
                new CreateLeadCommand(
                    "Contact Test",
                    "contact@test.com",
                    "(555) 123-4567",
                    "Test Company",
                    CompanyIndustry.Tech,
                    DateTime.UtcNow.AddDays(1),
                    "Initial callback"
                ),
                CancellationToken.None
            );

            var lead = await Repo.Leads.GetById(leadId, CancellationToken.None);
            var ncl = await Repo.NoCallList.GetByContactId(contactId, CancellationToken.None);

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

            var lead = await Repo.Leads.GetById(leadId, CancellationToken.None);
            var contact = await Repo.Contacts.GetById(lead!.ContactId, CancellationToken.None);
            var company = await Repo.Companies.GetById(contact!.CompanyId, CancellationToken.None);
            var isOnNcl = await Repo.NoCallList.IsContactBlocked(
                contact.Id,
                CancellationToken.None
            );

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
        public async Task LeadCreation_SoftDeletedContact_ThrowsControlledRule()
        {
            var companyId = await Repo.Companies.Create(
                new Company
                {
                    Name = "Deleted Contact Company",
                    Industry = CompanyIndustry.Tech,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );
            var contactId = await Repo.Contacts.Create(
                new Contact
                {
                    Name = "Deleted Contact",
                    Email = "deleted-contact-lead@test.com",
                    Phone = "(555) 123-4567",
                    CompanyId = companyId,
                    CreatedBy = EmployeeId,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );
            await Repo.Contacts.SoftDelete(contactId, CancellationToken.None);

            var exception = Assert.ThrowsAsync<SoftDeletedLeadTargetException>(() =>
                CreateLeadHandler()
                    .Handle(
                        new CreateLeadCommand(
                            "Deleted Contact",
                            "deleted-contact-lead@test.com",
                            "(555) 123-4567",
                            "Deleted Contact Company",
                            CompanyIndustry.Tech,
                            DateTime.UtcNow.AddDays(1),
                            "Initial callback"
                        ),
                        CancellationToken.None
                    )
            );

            var leadCount = await CountRows(
                "SELECT COUNT(*) FROM sales_Leads WHERE ContactId = @contactId;",
                ("@contactId", contactId)
            );

            Assert.Multiple(() =>
            {
                Assert.That(
                    exception!.Message,
                    Is.EqualTo(SoftDeletedLeadTargetException.ErrorMessage)
                );
                Assert.That(leadCount, Is.EqualTo(0));
            });
        }

        [Test]
        public async Task LeadCreation_SoftDeletedCompany_ThrowsControlledRule()
        {
            var companyId = await Repo.Companies.Create(
                new Company
                {
                    Name = "Deleted Company Lead Target",
                    Industry = CompanyIndustry.Other,
                    CustomIndustryName = "Utilities",
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );
            await Repo.Companies.SoftDelete(companyId, CancellationToken.None);

            var exception = Assert.ThrowsAsync<SoftDeletedLeadTargetException>(() =>
                CreateLeadHandler()
                    .Handle(
                        new CreateLeadCommand(
                            "New Contact",
                            "new-contact-at-deleted-company@test.com",
                            "(555) 123-4567",
                            "Deleted Company Lead Target",
                            CompanyIndustry.Other,
                            DateTime.UtcNow.AddDays(1),
                            "Initial callback",
                            CompanyCustomIndustryName: "Utilities"
                        ),
                        CancellationToken.None
                    )
            );

            var contactCount = await CountRows(
                """
                SELECT COUNT(*)
                FROM sales_Contacts
                WHERE Email = @email;
                """,
                ("@email", "new-contact-at-deleted-company@test.com")
            );

            Assert.Multiple(() =>
            {
                Assert.That(
                    exception!.Message,
                    Is.EqualTo(SoftDeletedLeadTargetException.ErrorMessage)
                );
                Assert.That(contactCount, Is.EqualTo(0));
            });
        }

        [Test]
        public async Task CompletingFollowUp_CreatesNewFollowUpWhenQualified()
        {
            var leadId = await CreateLead();
            var existingFollowUps = await Repo.FollowUps.GetByLeadId(
                leadId,
                1,
                50,
                CancellationToken.None
            );
            var followUpId = existingFollowUps.Items.Single().Id;

            var markHandler = CreateMarkFollowUpHandler();

            var command = new MarkFollowUpCompletedCommand(
                followUpId,
                DateTime.UtcNow,
                FollowUpCompletionResult.NotReady,
                DateTime.UtcNow.AddDays(2),
                "Second follow-up"
            );

            await markHandler.Handle(command, CancellationToken.None);

            var lead = await Repo.Leads.GetById(leadId, CancellationToken.None);
            var followUps = await Repo.FollowUps.GetByLeadId(leadId, 1, 50, CancellationToken.None);

            Assert.Multiple(() =>
            {
                Assert.That(lead!.Status, Is.EqualTo(LeadStatus.Qualified));
                Assert.That(
                    followUps.Items,
                    Has.Count.EqualTo(2),
                    "Completing the initial follow-up as not ready should create one next follow-up"
                );
            });
        }

        [Test]
        public async Task CompletingFollowUp_Bought_UpdatesLeadToWon_AndCreatesOrder()
        {
            // Lead + initial follow-up
            var leadId = await CreateLead();

            var followUpId = await Repo.FollowUps.Create(
                new FollowUp
                {
                    LeadId = leadId,
                    AssignedTo = EmployeeId,
                    DueAt = DateTime.UtcNow.AddDays(1),
                    Notes = "Final follow-up",
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );

            var markHandler = CreateMarkFollowUpHandler();
            var completedAt = DateTime.UtcNow;

            var completion = await markHandler.Handle(
                new MarkFollowUpCompletedCommand(
                    followUpId,
                    completedAt,
                    FollowUpCompletionResult.Bought
                ),
                CancellationToken.None
            );

            var lead = await Repo.Leads.GetById(leadId, CancellationToken.None);
            var orders = await Repo.Orders.GetByLeadId(leadId, 1, 50, CancellationToken.None);
            var createdOrder = await Repo.Orders.GetById(
                orders.Items.Single().Id,
                CancellationToken.None
            );

            Assert.Multiple(() =>
            {
                Assert.That(lead!.Status, Is.EqualTo(LeadStatus.Won));
                Assert.That(orders.Items, Has.Count.EqualTo(1));
                Assert.That(completion.LeadId, Is.EqualTo(leadId));
                Assert.That(completion.OrderId, Is.EqualTo(orders.Items.Single().Id));
                Assert.That(completion.Result, Is.EqualTo(FollowUpCompletionResult.Bought));
                Assert.That(createdOrder, Is.Not.Null);
                Assert.That(createdOrder!.LeadId, Is.EqualTo(leadId));
                Assert.That(createdOrder.SalesRepId, Is.EqualTo(EmployeeId));
                Assert.That(createdOrder.TotalAmount, Is.EqualTo(0m));
                Assert.That(
                    createdOrder.CreatedAt,
                    Is.EqualTo(completedAt).Within(TimeSpan.FromSeconds(1))
                );
            });
        }

        [Test]
        public async Task CompletingFollowUp_Declined_UpdatesLeadToLost()
        {
            var leadId = await CreateLead();

            var followUpId = await Repo.FollowUps.Create(
                new FollowUp
                {
                    LeadId = leadId,
                    AssignedTo = EmployeeId,
                    DueAt = DateTime.UtcNow.AddDays(1),
                    Notes = "Final follow-up",
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );

            var markHandler = CreateMarkFollowUpHandler();

            await markHandler.Handle(
                new MarkFollowUpCompletedCommand(
                    followUpId,
                    DateTime.UtcNow,
                    FollowUpCompletionResult.Declined
                ),
                CancellationToken.None
            );

            var lead = await Repo.Leads.GetById(leadId, CancellationToken.None);

            Assert.That(lead!.Status, Is.EqualTo(LeadStatus.Lost));
        }

        [Test]
        public async Task CompletingFollowUp_UpdatesLastContactedAndExpiresAt()
        {
            var leadId = await CreateLead();
            var lead = await Repo.Leads.GetById(leadId, CancellationToken.None);

            var followUpId = await Repo.FollowUps.Create(
                new FollowUp
                {
                    LeadId = leadId,
                    AssignedTo = EmployeeId,
                    DueAt = DateTime.UtcNow.AddDays(1),
                    Notes = "Follow-up notes",
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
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
                ),
                CancellationToken.None
            );

            var contact = await Repo.Contacts.GetById(lead!.ContactId, CancellationToken.None);
            var ncl = await Repo.NoCallList.GetByContactId(lead.ContactId, CancellationToken.None);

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
            await Repo.Leads.UpdateStatus(leadId, LeadStatus.Won, CancellationToken.None);

            var createOrderHandler = new CreateOrderHandler(
                NullLogger<CreateOrderHandler>.Instance,
                new CurrentUserMock(EmployeeId, EmployeeRole.SalesRep),
                Repo
            );

            var orderId = await createOrderHandler.Handle(
                new CreateOrderCommand(leadId),
                CancellationToken.None
            );
            var order = await Repo.Orders.GetDtoById(orderId, CancellationToken.None);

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
                new CurrentUserMock(EmployeeId, EmployeeRole.SalesRep),
                Repo
            );

            Assert.ThrowsAsync<BusinessRuleException>(async () =>
                await createOrderHandler.Handle(
                    new CreateOrderCommand(leadId),
                    CancellationToken.None
                )
            );

            // Verify no order was created
            var orders = await Repo.Orders.GetAll(1, 50, null, CancellationToken.None);
            Assert.That(orders.Items, Is.Empty);
        }

        [Test]
        public async Task LeadCreation_Throws_WhenContactOnNoCallList()
        {
            // Step 1: Ensure company and contact added beforehand
            var companyId = await Repo.Companies.Create(
                new Company
                {
                    Name = "Test Company",
                    Industry = CompanyIndustry.Tech,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );

            var contactId = await Repo.Contacts.Create(
                new Contact
                {
                    Name = "Contact Test",
                    Email = "contact@test.com",
                    Phone = "(555) 123-4567",
                    CompanyId = companyId,
                    CreatedBy = EmployeeId,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );

            // Step 2: Add contact to NCL manually
            await Repo.NoCallList.AddContactEntry(
                contactId,
                "Test NCL",
                EmployeeId,
                CancellationToken.None
            );

            Assert.ThrowsAsync<BusinessRuleException>(async () =>
            {
                await CreateLead();
            });
        }

        [Test]
        public async Task FollowUpCanBeAssignedToManager()
        {
            // Create manager
            var managerId = await Repo.Employees.Create(
                new Employee
                {
                    Name = "Manager Test",
                    Role = EmployeeRole.SalesManager,
                    Email = "manager@test.com",
                    PasswordHash = "",
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );

            // Lead
            var leadId = await CreateLead();

            // Create follow-up assigned to manager
            var followUpId = await Repo.FollowUps.Create(
                new FollowUp
                {
                    LeadId = leadId,
                    AssignedTo = managerId,
                    DueAt = DateTime.UtcNow.AddDays(1),
                    Notes = "Manager follow-up",
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );

            var followUp = await Repo.FollowUps.GetById(followUpId, CancellationToken.None);
            Assert.That(followUp!.AssignedTo, Is.EqualTo(managerId));
        }

        [Test]
        public async Task CompletingFollowUp_Throws_WhenLeadAlreadyClosed()
        {
            var leadId = await CreateLead();
            await Repo.Leads.UpdateStatus(leadId, LeadStatus.Won, CancellationToken.None);

            var followUpId = await Repo.FollowUps.Create(
                new FollowUp
                {
                    LeadId = leadId,
                    AssignedTo = EmployeeId,
                    DueAt = DateTime.UtcNow.AddDays(1),
                    Notes = "Follow-up notes 123",
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );

            var markHandler = CreateMarkFollowUpHandler();

            Assert.ThrowsAsync<InvalidOperationException>(async () =>
            {
                await markHandler.Handle(
                    new MarkFollowUpCompletedCommand(
                        followUpId,
                        DateTime.UtcNow,
                        FollowUpCompletionResult.Bought
                    ),
                    CancellationToken.None
                );
            });
        }

        [Test]
        public async Task CompletingFollowUp_RollsBackOnFailure()
        {
            var leadId = await CreateLead();

            var followUpId = await Repo.FollowUps.Create(
                new FollowUp
                {
                    LeadId = leadId,
                    AssignedTo = EmployeeId,
                    DueAt = DateTime.UtcNow.AddDays(1),
                    Notes = "Follow-up",
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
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
                    ),
                    CancellationToken.None
                );
            });

            var followUp = await Repo.FollowUps.GetById(followUpId, CancellationToken.None);
            var lead = await Repo.Leads.GetById(leadId, CancellationToken.None);
            var contact = await Repo.Contacts.GetById(lead!.ContactId, CancellationToken.None);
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
            var lead = await Repo.Leads.GetById(leadId, CancellationToken.None);

            var ncl = await Repo.NoCallList.GetByContactId(lead!.ContactId, CancellationToken.None);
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
                new CurrentUserMock(EmployeeId, EmployeeRole.SalesRep),
                UnitOfWork,
                Repo,
                new NoOpBackgroundJobScheduler()
            );
            var leadId = await createLeadHandler.Handle(
                new CreateLeadCommand(
                    "Contact Test",
                    "contact@test.com",
                    "(555) 123-4567",
                    "Test Company",
                    CompanyIndustry.Tech,
                    DateTime.UtcNow.AddDays(1),
                    "Initial callback"
                ),
                CancellationToken.None
            );

            var followUpId = await Repo.FollowUps.Create(
                new FollowUp
                {
                    LeadId = leadId,
                    AssignedTo = EmployeeId,
                    DueAt = DateTime.UtcNow.AddDays(1),
                    Notes = "Follow-up",
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );

            var markHandler = CreateMarkFollowUpHandler();

            var command = new MarkFollowUpCompletedCommand(
                followUpId,
                DateTime.UtcNow,
                FollowUpCompletionResult.NotReady // => Qualified
            // Missing NewFollowUpDueAt and Notes
            );

            Assert.ThrowsAsync<BusinessRuleException>(async () =>
            {
                await markHandler.Handle(command, CancellationToken.None);
            });
        }

        [Test]
        public async Task CompletingFollowUp_Twice_Throws()
        {
            var leadId = await CreateLead();

            var followUpId = await Repo.FollowUps.Create(
                new FollowUp
                {
                    LeadId = leadId,
                    AssignedTo = EmployeeId,
                    DueAt = DateTime.UtcNow.AddDays(1),
                    Notes = "Follow-up",
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );

            var handler = CreateMarkFollowUpHandler();

            await handler.Handle(
                new MarkFollowUpCompletedCommand(
                    followUpId,
                    DateTime.UtcNow,
                    FollowUpCompletionResult.Bought
                ),
                CancellationToken.None
            );

            Assert.ThrowsAsync<InvalidOperationException>(async () =>
                await handler.Handle(
                    new MarkFollowUpCompletedCommand(
                        followUpId,
                        DateTime.UtcNow,
                        FollowUpCompletionResult.Bought
                    ),
                    CancellationToken.None
                )
            );
        }

        [Test]
        public async Task CreatingOrder_TwiceForSameLead_Throws()
        {
            var leadId = await CreateLead();
            await Repo.Leads.UpdateStatus(leadId, LeadStatus.Won, CancellationToken.None);

            var handler = new CreateOrderHandler(
                NullLogger<CreateOrderHandler>.Instance,
                new CurrentUserMock(EmployeeId, EmployeeRole.SalesRep),
                Repo
            );

            await handler.Handle(new CreateOrderCommand(leadId), CancellationToken.None);

            Assert.ThrowsAsync<BusinessRuleException>(async () =>
                await handler.Handle(new CreateOrderCommand(leadId), CancellationToken.None)
            );
        }

        [Test]
        public async Task CompletingFollowUp_AssignedToOtherRep_Throws()
        {
            var otherRep = await Repo.Employees.Create(
                new Employee
                {
                    Name = "Other Rep",
                    Role = EmployeeRole.SalesRep,
                    Email = "other@test.com",
                    PasswordHash = "",
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );

            var leadId = await CreateLead();

            var followUpId = await Repo.FollowUps.Create(
                new FollowUp
                {
                    LeadId = leadId,
                    AssignedTo = otherRep,
                    DueAt = DateTime.UtcNow.AddDays(1),
                    Notes = "Other rep follow-up",
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );

            var handler = CreateMarkFollowUpHandler();

            Assert.ThrowsAsync<ForbiddenException>(async () =>
                await handler.Handle(
                    new MarkFollowUpCompletedCommand(
                        followUpId,
                        DateTime.UtcNow,
                        FollowUpCompletionResult.Bought
                    ),
                    CancellationToken.None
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

    public class NoOpBackgroundJobScheduler : IBackgroundJobScheduler
    {
        public void Enqueue<TJob>()
            where TJob : class, IPlainBackgroundJob { }

        public void Schedule<TJob>(TimeSpan delay)
            where TJob : class, IPlainBackgroundJob { }

        public void Enqueue<TJob>(System.Linq.Expressions.Expression<Func<TJob, Task>> job)
            where TJob : IBackgroundJob { }

        public void Schedule<TJob>(
            System.Linq.Expressions.Expression<Func<TJob, Task>> job,
            TimeSpan delay
        )
            where TJob : IBackgroundJob { }
    }
}
