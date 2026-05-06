using Microsoft.Extensions.Logging.Abstractions;
using SalesPlatform.Application.Abstractions.Auth;
using SalesPlatform.Application.Abstractions.BackgroundJobs;
using SalesPlatform.Application.Companies.Commands;
using SalesPlatform.Application.Companies.Handlers;
using SalesPlatform.Application.Contacts.Commands;
using SalesPlatform.Application.Contacts.Handlers;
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

        private Repository _repo = null!;

        [SetUp]
        public async Task SeedData()
        {
            _repo = new Repository(UnitOfWork, Factory);

            _employeeId = await _repo.Employees.Create(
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
        }

        [Test]
        public async Task LeadCreation_CompanyAndContactExist_AddsLeadAndAddsContactToNCL()
        {
            var companyId = await _repo.Companies.Create(
                new Company
                {
                    Name = "Test Company",
                    Industry = CompanyIndustry.Tech,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );

            var contactId = await _repo.Contacts.Create(
                new Contact
                {
                    Name = "Contact Test",
                    Email = "contact@test.com",
                    Phone = "123456",
                    CompanyId = companyId,
                    CreatedBy = _employeeId,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );

            var createLeadHandler = new CreateLeadHandler(
                NullLogger<CreateLeadHandler>.Instance,
                new CurrentUserMock(_employeeId, EmployeeRole.SalesRep),
                UnitOfWork,
                _repo,
                new NoOpBackgroundJobScheduler()
            );

            var leadId = await createLeadHandler.Handle(
                new CreateLeadCommand(
                    "Contact Test",
                    "contact@test.com",
                    "123456",
                    "Test Company",
                    CompanyIndustry.Tech,
                    DateTime.UtcNow.AddDays(1),
                    "Initial callback"
                ),
                CancellationToken.None
            );

            var lead = await _repo.Leads.GetById(leadId, CancellationToken.None);
            var ncl = await _repo.NoCallList.GetByContactId(contactId, CancellationToken.None);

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

            var lead = await _repo.Leads.GetById(leadId, CancellationToken.None);
            var contact = await _repo.Contacts.GetById(lead!.ContactId, CancellationToken.None);
            var company = await _repo.Companies.GetById(contact!.CompanyId, CancellationToken.None);
            var isOnNcl = await _repo.NoCallList.IsContactBlocked(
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
            var companyId = await _repo.Companies.Create(
                new Company
                {
                    Name = "Deleted Contact Company",
                    Industry = CompanyIndustry.Tech,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );
            var contactId = await _repo.Contacts.Create(
                new Contact
                {
                    Name = "Deleted Contact",
                    Email = "deleted-contact-lead@test.com",
                    Phone = "123456",
                    CompanyId = companyId,
                    CreatedBy = _employeeId,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );
            await _repo.Contacts.SoftDelete(contactId, CancellationToken.None);

            var exception = Assert.ThrowsAsync<SoftDeletedLeadTargetException>(() =>
                CreateLeadHandler()
                    .Handle(
                        new CreateLeadCommand(
                            "Deleted Contact",
                            "deleted-contact-lead@test.com",
                            "123456",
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
            var companyId = await _repo.Companies.Create(
                new Company
                {
                    Name = "Deleted Company Lead Target",
                    Industry = CompanyIndustry.Other,
                    CustomIndustryName = "Utilities",
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );
            await _repo.Companies.SoftDelete(companyId, CancellationToken.None);

            var exception = Assert.ThrowsAsync<SoftDeletedLeadTargetException>(() =>
                CreateLeadHandler()
                    .Handle(
                        new CreateLeadCommand(
                            "New Contact",
                            "new-contact-at-deleted-company@test.com",
                            "123456",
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
            var existingFollowUps = await _repo.FollowUps.GetByLeadId(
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

            var lead = await _repo.Leads.GetById(leadId, CancellationToken.None);
            var followUps = await _repo.FollowUps.GetByLeadId(
                leadId,
                1,
                50,
                CancellationToken.None
            );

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

            var followUpId = await _repo.FollowUps.Create(
                new FollowUp
                {
                    LeadId = leadId,
                    AssignedTo = _employeeId,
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

            var lead = await _repo.Leads.GetById(leadId, CancellationToken.None);
            var orders = await _repo.Orders.GetByLeadId(leadId, 1, 50, CancellationToken.None);
            var createdOrder = await _repo.Orders.GetById(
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
                Assert.That(createdOrder.SalesRepId, Is.EqualTo(_employeeId));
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

            var followUpId = await _repo.FollowUps.Create(
                new FollowUp
                {
                    LeadId = leadId,
                    AssignedTo = _employeeId,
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

            var lead = await _repo.Leads.GetById(leadId, CancellationToken.None);

            Assert.That(lead!.Status, Is.EqualTo(LeadStatus.Lost));
        }

        [Test]
        public async Task CompletingFollowUp_UpdatesLastContactedAndExpiresAt()
        {
            var leadId = await CreateLead();
            var lead = await _repo.Leads.GetById(leadId, CancellationToken.None);

            var followUpId = await _repo.FollowUps.Create(
                new FollowUp
                {
                    LeadId = leadId,
                    AssignedTo = _employeeId,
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

            var contact = await _repo.Contacts.GetById(lead!.ContactId, CancellationToken.None);
            var ncl = await _repo.NoCallList.GetByContactId(lead.ContactId, CancellationToken.None);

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
            await _repo.Leads.UpdateStatus(leadId, LeadStatus.Won, CancellationToken.None);

            var createOrderHandler = new CreateOrderHandler(
                NullLogger<CreateOrderHandler>.Instance,
                new CurrentUserMock(_employeeId, EmployeeRole.SalesRep),
                _repo
            );

            var orderId = await createOrderHandler.Handle(
                new CreateOrderCommand(leadId),
                CancellationToken.None
            );
            var order = await _repo.Orders.GetDtoById(orderId, CancellationToken.None);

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
                _repo
            );

            Assert.ThrowsAsync<BusinessRuleException>(async () =>
                await createOrderHandler.Handle(
                    new CreateOrderCommand(leadId),
                    CancellationToken.None
                )
            );

            // Verify no order was created
            var orders = await _repo.Orders.GetAll(1, 50, CancellationToken.None);
            Assert.That(orders.Items, Is.Empty);
        }

        [Test]
        public async Task LeadCreation_Throws_WhenContactOnNoCallList()
        {
            // Step 1: Ensure company and contact added beforehand
            var companyId = await _repo.Companies.Create(
                new Company
                {
                    Name = "Test Company",
                    Industry = CompanyIndustry.Tech,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );

            var contactId = await _repo.Contacts.Create(
                new Contact
                {
                    Name = "Contact Test",
                    Email = "contact@test.com",
                    Phone = "123456",
                    CompanyId = companyId,
                    CreatedBy = _employeeId,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );

            // Step 2: Add contact to NCL manually
            await _repo.NoCallList.AddContactEntry(
                contactId,
                "Test NCL",
                _employeeId,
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
            var managerId = await _repo.Employees.Create(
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
            var followUpId = await _repo.FollowUps.Create(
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

            var followUp = await _repo.FollowUps.GetById(followUpId, CancellationToken.None);
            Assert.That(followUp!.AssignedTo, Is.EqualTo(managerId));
        }

        [Test]
        public async Task CompletingFollowUp_Throws_WhenLeadAlreadyClosed()
        {
            var leadId = await CreateLead();
            await _repo.Leads.UpdateStatus(leadId, LeadStatus.Won, CancellationToken.None);

            var followUpId = await _repo.FollowUps.Create(
                new FollowUp
                {
                    LeadId = leadId,
                    AssignedTo = _employeeId,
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

            var followUpId = await _repo.FollowUps.Create(
                new FollowUp
                {
                    LeadId = leadId,
                    AssignedTo = _employeeId,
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

            var followUp = await _repo.FollowUps.GetById(followUpId, CancellationToken.None);
            var lead = await _repo.Leads.GetById(leadId, CancellationToken.None);
            var contact = await _repo.Contacts.GetById(lead!.ContactId, CancellationToken.None);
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
            var lead = await _repo.Leads.GetById(leadId, CancellationToken.None);

            var ncl = await _repo.NoCallList.GetByContactId(
                lead!.ContactId,
                CancellationToken.None
            );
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
                _repo,
                new NoOpBackgroundJobScheduler()
            );
            var leadId = await createLeadHandler.Handle(
                new CreateLeadCommand(
                    "Contact Test",
                    "contact@test.com",
                    "123456",
                    "Test Company",
                    CompanyIndustry.Tech,
                    DateTime.UtcNow.AddDays(1),
                    "Initial callback"
                ),
                CancellationToken.None
            );

            var followUpId = await _repo.FollowUps.Create(
                new FollowUp
                {
                    LeadId = leadId,
                    AssignedTo = _employeeId,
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

            var followUpId = await _repo.FollowUps.Create(
                new FollowUp
                {
                    LeadId = leadId,
                    AssignedTo = _employeeId,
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
            await _repo.Leads.UpdateStatus(leadId, LeadStatus.Won, CancellationToken.None);

            var handler = new CreateOrderHandler(
                NullLogger<CreateOrderHandler>.Instance,
                new CurrentUserMock(_employeeId, EmployeeRole.SalesRep),
                _repo
            );

            await handler.Handle(new CreateOrderCommand(leadId), CancellationToken.None);

            Assert.ThrowsAsync<BusinessRuleException>(async () =>
                await handler.Handle(new CreateOrderCommand(leadId), CancellationToken.None)
            );
        }

        [Test]
        public async Task SoftDeleteLead_SoftDeletesLeadFollowUpsAndOrders()
        {
            var leadId = await CreateLead();
            await _repo.FollowUps.Create(
                new FollowUp
                {
                    LeadId = leadId,
                    AssignedTo = _employeeId,
                    DueAt = DateTime.UtcNow.AddDays(2),
                    Notes = "Second follow-up",
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );
            await _repo.Leads.UpdateStatus(leadId, LeadStatus.Won, CancellationToken.None);

            var orderId = await new CreateOrderHandler(
                NullLogger<CreateOrderHandler>.Instance,
                new CurrentUserMock(_employeeId, EmployeeRole.SalesRep),
                _repo
            ).Handle(new CreateOrderCommand(leadId), CancellationToken.None);

            var productId = await _repo.Products.Create(
                new Product
                {
                    Name = "Workflow product",
                    Description = "Workflow test product",
                    Price = 100m,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );

            await _repo.OrderItems.Create(
                new OrderItem
                {
                    OrderId = orderId,
                    ProductId = productId,
                    Quantity = 2,
                    UnitPrice = 100m,
                    DiscountPercent = 0,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );

            await new SoftDeleteLeadHandler(
                NullLogger<SoftDeleteLeadHandler>.Instance,
                new CurrentUserMock(_employeeId, EmployeeRole.Admin),
                UnitOfWork,
                _repo
            ).Handle(new SoftDeleteLeadCommand(leadId), CancellationToken.None);

            var visibleLead = await _repo.Leads.GetById(leadId, CancellationToken.None);
            var visibleFollowUps = await _repo.FollowUps.GetByLeadId(
                leadId,
                1,
                50,
                CancellationToken.None
            );
            var visibleOrders = await _repo.Orders.GetByLeadId(
                leadId,
                1,
                50,
                CancellationToken.None
            );

            var deletedLeadCount = await CountRows(
                "SELECT COUNT(*) FROM sales_Leads WHERE Id = @id AND IsDeleted = 1;",
                ("@id", leadId)
            );
            var deletedFollowUpCount = await CountRows(
                "SELECT COUNT(*) FROM sales_FollowUps WHERE LeadId = @leadId AND IsDeleted = 1;",
                ("@leadId", leadId)
            );
            var deletedOrderCount = await CountRows(
                "SELECT COUNT(*) FROM operations_Orders WHERE LeadId = @leadId AND IsDeleted = 1;",
                ("@leadId", leadId)
            );
            var orderItemCount = await CountRows(
                "SELECT COUNT(*) FROM operations_OrderItems WHERE OrderId = @orderId;",
                ("@orderId", orderId)
            );

            Assert.Multiple(() =>
            {
                Assert.That(visibleLead, Is.Null);
                Assert.That(visibleFollowUps.Items, Is.Empty);
                Assert.That(visibleOrders.Items, Is.Empty);
                Assert.That(deletedLeadCount, Is.EqualTo(1));
                Assert.That(deletedFollowUpCount, Is.EqualTo(2));
                Assert.That(deletedOrderCount, Is.EqualTo(1));
                Assert.That(orderItemCount, Is.EqualTo(1));
            });
        }

        [Test]
        public async Task SoftDeleteContact_SoftDeletesContactAndAllRelatedLeadGraphs()
        {
            var firstLeadId = await CreateLead();
            var firstLead = await _repo.Leads.GetById(firstLeadId, CancellationToken.None);
            var contactId = firstLead!.ContactId;

            var secondLeadId = await _repo.Leads.Create(
                new Lead
                {
                    ContactId = contactId,
                    SalesRepId = _employeeId,
                    Status = LeadStatus.Contacted,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );
            await _repo.FollowUps.Create(
                new FollowUp
                {
                    LeadId = secondLeadId,
                    AssignedTo = _employeeId,
                    DueAt = DateTime.UtcNow.AddDays(2),
                    Notes = "Second lead follow-up",
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );
            await _repo.Leads.UpdateStatus(firstLeadId, LeadStatus.Won, CancellationToken.None);
            await _repo.Leads.UpdateStatus(secondLeadId, LeadStatus.Won, CancellationToken.None);

            var firstOrderId = await CreateOrder(firstLeadId);
            var secondOrderId = await CreateOrder(secondLeadId);
            await AddOrderItem(firstOrderId);
            await AddOrderItem(secondOrderId);

            await new SoftDeleteContactHandler(
                NullLogger<SoftDeleteContactHandler>.Instance,
                new CurrentUserMock(_employeeId, EmployeeRole.Admin),
                Cache,
                UnitOfWork,
                _repo
            ).Handle(new SoftDeleteContactCommand(contactId), CancellationToken.None);

            var visibleContact = await _repo.Contacts.GetById(contactId, CancellationToken.None);
            var visibleLeads = await _repo.Leads.GetByContactId(
                contactId,
                1,
                50,
                CancellationToken.None
            );
            var visibleFirstFollowUps = await _repo.FollowUps.GetByLeadId(
                firstLeadId,
                1,
                50,
                CancellationToken.None
            );
            var visibleSecondFollowUps = await _repo.FollowUps.GetByLeadId(
                secondLeadId,
                1,
                50,
                CancellationToken.None
            );
            var visibleFirstOrders = await _repo.Orders.GetByLeadId(
                firstLeadId,
                1,
                50,
                CancellationToken.None
            );
            var visibleSecondOrders = await _repo.Orders.GetByLeadId(
                secondLeadId,
                1,
                50,
                CancellationToken.None
            );
            var lingeringNoCallListEntry = await _repo.NoCallList.GetByContactId(
                contactId,
                CancellationToken.None
            );

            var deletedContactCount = await CountRows(
                "SELECT COUNT(*) FROM sales_Contacts WHERE Id = @id AND IsDeleted = 1;",
                ("@id", contactId)
            );
            var deletedLeadCount = await CountRows(
                "SELECT COUNT(*) FROM sales_Leads WHERE ContactId = @contactId AND IsDeleted = 1;",
                ("@contactId", contactId)
            );
            var deletedFollowUpCount = await CountRows(
                """
                SELECT COUNT(*)
                FROM sales_FollowUps f
                JOIN sales_Leads l ON l.Id = f.LeadId
                WHERE l.ContactId = @contactId
                    AND f.IsDeleted = 1;
                """,
                ("@contactId", contactId)
            );
            var deletedOrderCount = await CountRows(
                """
                SELECT COUNT(*)
                FROM operations_Orders o
                JOIN sales_Leads l ON l.Id = o.LeadId
                WHERE l.ContactId = @contactId
                    AND o.IsDeleted = 1;
                """,
                ("@contactId", contactId)
            );
            var orderItemCount = await CountRows(
                """
                SELECT COUNT(*)
                FROM operations_OrderItems
                WHERE OrderId IN (@firstOrderId, @secondOrderId);
                """,
                ("@firstOrderId", firstOrderId),
                ("@secondOrderId", secondOrderId)
            );

            Assert.Multiple(() =>
            {
                Assert.That(visibleContact, Is.Null);
                Assert.That(visibleLeads.Items, Is.Empty);
                Assert.That(visibleFirstFollowUps.Items, Is.Empty);
                Assert.That(visibleSecondFollowUps.Items, Is.Empty);
                Assert.That(visibleFirstOrders.Items, Is.Empty);
                Assert.That(visibleSecondOrders.Items, Is.Empty);
                Assert.That(lingeringNoCallListEntry, Is.Null);
                Assert.That(deletedContactCount, Is.EqualTo(1));
                Assert.That(deletedLeadCount, Is.EqualTo(2));
                Assert.That(deletedFollowUpCount, Is.EqualTo(2));
                Assert.That(deletedOrderCount, Is.EqualTo(2));
                Assert.That(orderItemCount, Is.EqualTo(2));
            });
        }

        [Test]
        public async Task SoftDeleteCompany_SoftDeletesCompanyAndAllRelatedContactGraphs()
        {
            var companyId = await _repo.Companies.Create(
                new Company
                {
                    Name = "Cascade Company",
                    Industry = CompanyIndustry.Tech,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );
            var firstContactId = await _repo.Contacts.Create(
                new Contact
                {
                    CompanyId = companyId,
                    Name = "First Contact",
                    Email = "first-contact@test.com",
                    Phone = "111",
                    CreatedBy = _employeeId,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );
            var secondContactId = await _repo.Contacts.Create(
                new Contact
                {
                    CompanyId = companyId,
                    Name = "Second Contact",
                    Email = "second-contact@test.com",
                    Phone = "222",
                    CreatedBy = _employeeId,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );

            var firstLeadId = await _repo.Leads.Create(
                new Lead
                {
                    ContactId = firstContactId,
                    SalesRepId = _employeeId,
                    Status = LeadStatus.Won,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );
            var secondLeadId = await _repo.Leads.Create(
                new Lead
                {
                    ContactId = secondContactId,
                    SalesRepId = _employeeId,
                    Status = LeadStatus.Won,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );
            await _repo.FollowUps.Create(
                new FollowUp
                {
                    LeadId = firstLeadId,
                    AssignedTo = _employeeId,
                    DueAt = DateTime.UtcNow.AddDays(1),
                    Notes = "First contact follow-up",
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );
            await _repo.FollowUps.Create(
                new FollowUp
                {
                    LeadId = secondLeadId,
                    AssignedTo = _employeeId,
                    DueAt = DateTime.UtcNow.AddDays(1),
                    Notes = "Second contact follow-up",
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );

            var firstOrderId = await CreateOrder(firstLeadId);
            var secondOrderId = await CreateOrder(secondLeadId);
            await AddOrderItem(firstOrderId);
            await AddOrderItem(secondOrderId);
            await _repo.NoCallList.AddCompanyEntry(
                companyId,
                "Manual company restriction",
                _employeeId,
                CancellationToken.None
            );
            await _repo.NoCallList.AddContactEntry(
                firstContactId,
                "Manual first contact restriction",
                _employeeId,
                CancellationToken.None
            );
            await _repo.NoCallList.AddContactEntry(
                secondContactId,
                "Manual second contact restriction",
                _employeeId,
                CancellationToken.None
            );

            await new SoftDeleteCompanyHandler(
                NullLogger<SoftDeleteCompanyHandler>.Instance,
                new CurrentUserMock(_employeeId, EmployeeRole.Admin),
                Cache,
                UnitOfWork,
                _repo
            ).Handle(new SoftDeleteCompanyCommand(companyId), CancellationToken.None);

            var visibleCompany = await _repo.Companies.GetById(companyId, CancellationToken.None);
            var visibleContacts = await _repo.Contacts.GetByCompanyId(
                companyId,
                1,
                50,
                null,
                CancellationToken.None
            );
            var visibleFirstLeads = await _repo.Leads.GetByContactId(
                firstContactId,
                1,
                50,
                CancellationToken.None
            );
            var visibleSecondLeads = await _repo.Leads.GetByContactId(
                secondContactId,
                1,
                50,
                CancellationToken.None
            );
            var visibleFirstOrders = await _repo.Orders.GetByLeadId(
                firstLeadId,
                1,
                50,
                CancellationToken.None
            );
            var visibleSecondOrders = await _repo.Orders.GetByLeadId(
                secondLeadId,
                1,
                50,
                CancellationToken.None
            );
            var lingeringCompanyNoCallListEntry = await _repo.NoCallList.GetByCompanyId(
                companyId,
                CancellationToken.None
            );
            var lingeringFirstContactNoCallListEntry = await _repo.NoCallList.GetByContactId(
                firstContactId,
                CancellationToken.None
            );
            var lingeringSecondContactNoCallListEntry = await _repo.NoCallList.GetByContactId(
                secondContactId,
                CancellationToken.None
            );

            var deletedCompanyCount = await CountRows(
                "SELECT COUNT(*) FROM operations_Companies WHERE Id = @id AND IsDeleted = 1;",
                ("@id", companyId)
            );
            var deletedContactCount = await CountRows(
                "SELECT COUNT(*) FROM sales_Contacts WHERE CompanyId = @companyId AND IsDeleted = 1;",
                ("@companyId", companyId)
            );
            var deletedLeadCount = await CountRows(
                """
                SELECT COUNT(*)
                FROM sales_Leads l
                JOIN sales_Contacts c ON c.Id = l.ContactId
                WHERE c.CompanyId = @companyId
                    AND l.IsDeleted = 1;
                """,
                ("@companyId", companyId)
            );
            var deletedFollowUpCount = await CountRows(
                """
                SELECT COUNT(*)
                FROM sales_FollowUps f
                JOIN sales_Leads l ON l.Id = f.LeadId
                JOIN sales_Contacts c ON c.Id = l.ContactId
                WHERE c.CompanyId = @companyId
                    AND f.IsDeleted = 1;
                """,
                ("@companyId", companyId)
            );
            var deletedOrderCount = await CountRows(
                """
                SELECT COUNT(*)
                FROM operations_Orders o
                JOIN sales_Leads l ON l.Id = o.LeadId
                JOIN sales_Contacts c ON c.Id = l.ContactId
                WHERE c.CompanyId = @companyId
                    AND o.IsDeleted = 1;
                """,
                ("@companyId", companyId)
            );
            var orderItemCount = await CountRows(
                """
                SELECT COUNT(*)
                FROM operations_OrderItems
                WHERE OrderId IN (@firstOrderId, @secondOrderId);
                """,
                ("@firstOrderId", firstOrderId),
                ("@secondOrderId", secondOrderId)
            );

            Assert.Multiple(() =>
            {
                Assert.That(visibleCompany, Is.Null);
                Assert.That(visibleContacts.Items, Is.Empty);
                Assert.That(visibleFirstLeads.Items, Is.Empty);
                Assert.That(visibleSecondLeads.Items, Is.Empty);
                Assert.That(visibleFirstOrders.Items, Is.Empty);
                Assert.That(visibleSecondOrders.Items, Is.Empty);
                Assert.That(lingeringCompanyNoCallListEntry, Is.Null);
                Assert.That(lingeringFirstContactNoCallListEntry, Is.Null);
                Assert.That(lingeringSecondContactNoCallListEntry, Is.Null);
                Assert.That(deletedCompanyCount, Is.EqualTo(1));
                Assert.That(deletedContactCount, Is.EqualTo(2));
                Assert.That(deletedLeadCount, Is.EqualTo(2));
                Assert.That(deletedFollowUpCount, Is.EqualTo(2));
                Assert.That(deletedOrderCount, Is.EqualTo(2));
                Assert.That(orderItemCount, Is.EqualTo(2));
            });
        }

        [Test]
        public async Task CompletingFollowUp_AssignedToOtherRep_Throws()
        {
            var otherRep = await _repo.Employees.Create(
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

            var followUpId = await _repo.FollowUps.Create(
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

        private CreateLeadHandler CreateLeadHandler()
        {
            return new CreateLeadHandler(
                NullLogger<CreateLeadHandler>.Instance,
                new CurrentUserMock(_employeeId, EmployeeRole.SalesRep),
                UnitOfWork,
                _repo,
                new NoOpBackgroundJobScheduler()
            );
        }

        private MarkFollowUpCompletedHandler CreateMarkFollowUpHandler()
        {
            return new MarkFollowUpCompletedHandler(
                NullLogger<MarkFollowUpCompletedHandler>.Instance,
                new CurrentUserMock(_employeeId, EmployeeRole.SalesRep),
                UnitOfWork,
                _repo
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
                        CompanyIndustry.Tech,
                        DateTime.UtcNow.AddDays(1),
                        "Initial callback"
                    ),
                    CancellationToken.None
                );
        }

        private async Task<long> CreateOrder(long leadId)
        {
            return await new CreateOrderHandler(
                NullLogger<CreateOrderHandler>.Instance,
                new CurrentUserMock(_employeeId, EmployeeRole.SalesRep),
                _repo
            ).Handle(new CreateOrderCommand(leadId), CancellationToken.None);
        }

        private async Task AddOrderItem(long orderId)
        {
            var productId = await _repo.Products.Create(
                new Product
                {
                    Name = $"Workflow product {orderId}",
                    Description = "Workflow test product",
                    Price = 100m,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );

            await _repo.OrderItems.Create(
                new OrderItem
                {
                    OrderId = orderId,
                    ProductId = productId,
                    Quantity = 1,
                    UnitPrice = 100m,
                    DiscountPercent = 0,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );
        }

        private async Task<int> CountRows(
            string sql,
            params (string Name, object Value)[] parameters
        )
        {
            await using var connection = await Factory.OpenConnectionAsync();
            await using var command = connection.CreateCommand();
            command.CommandText = sql;

            foreach (var (name, value) in parameters)
            {
                var parameter = command.CreateParameter();
                parameter.ParameterName = name;
                parameter.Value = value;
                command.Parameters.Add(parameter);
            }

            return Convert.ToInt32(await command.ExecuteScalarAsync());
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
