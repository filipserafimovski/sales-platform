using Microsoft.Extensions.Logging.Abstractions;
using SalesPlatform.Application.Companies.Commands;
using SalesPlatform.Application.Companies.Handlers;
using SalesPlatform.Application.Contacts.Commands;
using SalesPlatform.Application.Contacts.Handlers;
using SalesPlatform.Application.Employees.Commands;
using SalesPlatform.Application.Employees.Handlers;
using SalesPlatform.Application.Leads.Commands;
using SalesPlatform.Application.Leads.Handlers;
using SalesPlatform.Application.Orders.Commands;
using SalesPlatform.Application.Orders.Handlers;
using SalesPlatform.Application.Products.Commands;
using SalesPlatform.Application.Products.Handlers;
using SalesPlatform.Domain.Entities;
using SalesPlatform.Domain.Enums;

namespace SalesPlatform.Integration.Tests.Workflows
{
    [TestFixture]
    [NonParallelizable]
    public class DeletionWorkflowTests : WorkflowTestBase
    {
        [Test]
        public async Task SoftDeleteLead_SoftDeletesLeadFollowUpsAndOrders()
        {
            var leadId = await CreateLead();
            await Repo.FollowUps.Create(
                new FollowUp
                {
                    LeadId = leadId,
                    AssignedTo = EmployeeId,
                    DueAt = DateTime.UtcNow.AddDays(2),
                    Notes = "Second follow-up",
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );
            await Repo.Leads.UpdateStatus(leadId, LeadStatus.Won, CancellationToken.None);

            var orderId = await new CreateOrderHandler(
                NullLogger<CreateOrderHandler>.Instance,
                new CurrentUserMock(EmployeeId, EmployeeRole.SalesRep),
                Repo
            ).Handle(new CreateOrderCommand(leadId), CancellationToken.None);

            var productId = await Repo.Products.Create(
                new Product
                {
                    Name = "Workflow product",
                    Description = "Workflow test product",
                    Price = 100m,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );

            await Repo.OrderItems.Create(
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
                new CurrentUserMock(EmployeeId, EmployeeRole.Admin),
                UnitOfWork,
                Repo
            ).Handle(new SoftDeleteLeadCommand(leadId), CancellationToken.None);

            var visibleLead = await Repo.Leads.GetById(leadId, CancellationToken.None);
            var visibleFollowUps = await Repo.FollowUps.GetByLeadId(
                leadId,
                1,
                50,
                CancellationToken.None
            );
            var visibleOrders = await Repo.Orders.GetByLeadId(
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
        public async Task HardDeleteLead_HardDeletesLeadFollowUpsOrdersAndOrderItems()
        {
            var leadId = await CreateLead();
            await Repo.FollowUps.Create(
                new FollowUp
                {
                    LeadId = leadId,
                    AssignedTo = EmployeeId,
                    DueAt = DateTime.UtcNow.AddDays(2),
                    Notes = "Hard-delete lead follow-up",
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );
            await Repo.Leads.UpdateStatus(leadId, LeadStatus.Won, CancellationToken.None);

            var orderId = await CreateOrder(leadId);
            await AddOrderItem(orderId);

            await new SoftDeleteLeadHandler(
                NullLogger<SoftDeleteLeadHandler>.Instance,
                new CurrentUserMock(EmployeeId, EmployeeRole.Admin),
                UnitOfWork,
                Repo
            ).Handle(new SoftDeleteLeadCommand(leadId), CancellationToken.None);

            await new HardDeleteLeadHandler(
                NullLogger<HardDeleteLeadHandler>.Instance,
                new CurrentUserMock(EmployeeId, EmployeeRole.Admin),
                Cache,
                UnitOfWork,
                Repo
            ).Handle(new HardDeleteLeadCommand(leadId), CancellationToken.None);

            var leadCount = await CountRows(
                "SELECT COUNT(*) FROM sales_Leads WHERE Id = @id;",
                ("@id", leadId)
            );
            var followUpCount = await CountRows(
                "SELECT COUNT(*) FROM sales_FollowUps WHERE LeadId = @leadId;",
                ("@leadId", leadId)
            );
            var orderCount = await CountRows(
                "SELECT COUNT(*) FROM operations_Orders WHERE LeadId = @leadId;",
                ("@leadId", leadId)
            );
            var orderItemCount = await CountRows(
                "SELECT COUNT(*) FROM operations_OrderItems WHERE OrderId = @orderId;",
                ("@orderId", orderId)
            );

            Assert.Multiple(() =>
            {
                Assert.That(leadCount, Is.EqualTo(0));
                Assert.That(followUpCount, Is.EqualTo(0));
                Assert.That(orderCount, Is.EqualTo(0));
                Assert.That(orderItemCount, Is.EqualTo(0));
            });
        }

        [Test]
        public async Task HardDeleteOrder_HardDeletesOrderItemsThenOrder()
        {
            var leadId = await CreateLead();
            await Repo.Leads.UpdateStatus(leadId, LeadStatus.Won, CancellationToken.None);

            var orderId = await CreateOrder(leadId);
            await AddOrderItem(orderId);

            await new SoftDeleteOrderHandler(
                NullLogger<SoftDeleteOrderHandler>.Instance,
                new CurrentUserMock(EmployeeId, EmployeeRole.Admin),
                Repo
            ).Handle(new SoftDeleteOrderCommand(orderId), CancellationToken.None);

            await new HardDeleteOrderHandler(
                NullLogger<HardDeleteOrderHandler>.Instance,
                new CurrentUserMock(EmployeeId, EmployeeRole.Admin),
                Cache,
                UnitOfWork,
                Repo
            ).Handle(new HardDeleteOrderCommand(orderId), CancellationToken.None);

            var orderCount = await CountRows(
                "SELECT COUNT(*) FROM operations_Orders WHERE Id = @id;",
                ("@id", orderId)
            );
            var orderItemCount = await CountRows(
                "SELECT COUNT(*) FROM operations_OrderItems WHERE OrderId = @orderId;",
                ("@orderId", orderId)
            );
            var leadCount = await CountRows(
                "SELECT COUNT(*) FROM sales_Leads WHERE Id = @id;",
                ("@id", leadId)
            );

            Assert.Multiple(() =>
            {
                Assert.That(orderCount, Is.EqualTo(0));
                Assert.That(orderItemCount, Is.EqualTo(0));
                Assert.That(leadCount, Is.EqualTo(1));
            });
        }

        [Test]
        public async Task HardDeleteProduct_HardDeletesReferencingOrderItemsRecalculatesOrderTotalsAndDeletesProduct()
        {
            var leadId = await CreateLead();
            await Repo.Leads.UpdateStatus(leadId, LeadStatus.Won, CancellationToken.None);

            var orderId = await CreateOrder(leadId);
            var deletedProductId = await Repo.Products.Create(
                new Product
                {
                    Name = "Deleted Product Graph",
                    Description = "Used by product hard-delete workflow",
                    Price = 50m,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );
            var remainingProductId = await Repo.Products.Create(
                new Product
                {
                    Name = "Remaining Product Graph",
                    Description = "Used by product hard-delete workflow",
                    Price = 100m,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );

            await Repo.OrderItems.Create(
                new OrderItem
                {
                    OrderId = orderId,
                    ProductId = deletedProductId,
                    Quantity = 2,
                    UnitPrice = 50m,
                    DiscountPercent = 0,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );
            await Repo.OrderItems.Create(
                new OrderItem
                {
                    OrderId = orderId,
                    ProductId = remainingProductId,
                    Quantity = 1,
                    UnitPrice = 100m,
                    DiscountPercent = 0,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );
            await Repo.Orders.UpdateTotalAmount(orderId, 200m, CancellationToken.None);

            await new SoftDeleteProductHandler(
                NullLogger<SoftDeleteProductHandler>.Instance,
                new CurrentUserMock(EmployeeId, EmployeeRole.Admin),
                Repo,
                Cache
            ).Handle(new SoftDeleteProductCommand(deletedProductId), CancellationToken.None);

            await new HardDeleteProductHandler(
                NullLogger<HardDeleteProductHandler>.Instance,
                new CurrentUserMock(EmployeeId, EmployeeRole.Admin),
                UnitOfWork,
                Repo,
                Cache
            ).Handle(new HardDeleteProductCommand(deletedProductId), CancellationToken.None);

            var productCount = await CountRows(
                "SELECT COUNT(*) FROM operations_Products WHERE Id = @id;",
                ("@id", deletedProductId)
            );
            var deletedProductOrderItems = await CountRows(
                "SELECT COUNT(*) FROM operations_OrderItems WHERE ProductId = @productId;",
                ("@productId", deletedProductId)
            );
            var remainingProductOrderItems = await CountRows(
                "SELECT COUNT(*) FROM operations_OrderItems WHERE ProductId = @productId;",
                ("@productId", remainingProductId)
            );
            var order = await Repo.Orders.GetById(orderId, CancellationToken.None);

            Assert.Multiple(() =>
            {
                Assert.That(productCount, Is.EqualTo(0));
                Assert.That(deletedProductOrderItems, Is.EqualTo(0));
                Assert.That(remainingProductOrderItems, Is.EqualTo(1));
                Assert.That(order, Is.Not.Null);
                Assert.That(order!.TotalAmount, Is.EqualTo(100m));
            });
        }

        [Test]
        public async Task SoftDeleteContact_SoftDeletesContactAndAllRelatedLeadGraphs()
        {
            var firstLeadId = await CreateLead();
            var firstLead = await Repo.Leads.GetById(firstLeadId, CancellationToken.None);
            var contactId = firstLead!.ContactId;

            var secondLeadId = await Repo.Leads.Create(
                new Lead
                {
                    ContactId = contactId,
                    SalesRepId = EmployeeId,
                    Status = LeadStatus.Contacted,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );
            await Repo.FollowUps.Create(
                new FollowUp
                {
                    LeadId = secondLeadId,
                    AssignedTo = EmployeeId,
                    DueAt = DateTime.UtcNow.AddDays(2),
                    Notes = "Second lead follow-up",
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );
            await Repo.Leads.UpdateStatus(firstLeadId, LeadStatus.Won, CancellationToken.None);
            await Repo.Leads.UpdateStatus(secondLeadId, LeadStatus.Won, CancellationToken.None);

            var firstOrderId = await CreateOrder(firstLeadId);
            var secondOrderId = await CreateOrder(secondLeadId);
            await AddOrderItem(firstOrderId);
            await AddOrderItem(secondOrderId);

            await new SoftDeleteContactHandler(
                NullLogger<SoftDeleteContactHandler>.Instance,
                new CurrentUserMock(EmployeeId, EmployeeRole.Admin),
                Cache,
                UnitOfWork,
                Repo
            ).Handle(new SoftDeleteContactCommand(contactId), CancellationToken.None);

            var visibleContact = await Repo.Contacts.GetById(contactId, CancellationToken.None);
            var visibleLeads = await Repo.Leads.GetByContactId(
                contactId,
                1,
                50,
                CancellationToken.None
            );
            var visibleFirstFollowUps = await Repo.FollowUps.GetByLeadId(
                firstLeadId,
                1,
                50,
                CancellationToken.None
            );
            var visibleSecondFollowUps = await Repo.FollowUps.GetByLeadId(
                secondLeadId,
                1,
                50,
                CancellationToken.None
            );
            var visibleFirstOrders = await Repo.Orders.GetByLeadId(
                firstLeadId,
                1,
                50,
                CancellationToken.None
            );
            var visibleSecondOrders = await Repo.Orders.GetByLeadId(
                secondLeadId,
                1,
                50,
                CancellationToken.None
            );
            var lingeringNoCallListEntry = await Repo.NoCallList.GetByContactId(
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
        public async Task HardDeleteContact_HardDeletesContactAndAllRelatedLeadGraphs()
        {
            var firstLeadId = await CreateLead();
            var firstLead = await Repo.Leads.GetById(firstLeadId, CancellationToken.None);
            var contactId = firstLead!.ContactId;

            var secondLeadId = await Repo.Leads.Create(
                new Lead
                {
                    ContactId = contactId,
                    SalesRepId = EmployeeId,
                    Status = LeadStatus.Won,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );
            await Repo.FollowUps.Create(
                new FollowUp
                {
                    LeadId = secondLeadId,
                    AssignedTo = EmployeeId,
                    DueAt = DateTime.UtcNow.AddDays(2),
                    Notes = "Second lead hard-delete follow-up",
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );
            await Repo.Leads.UpdateStatus(firstLeadId, LeadStatus.Won, CancellationToken.None);

            var firstOrderId = await CreateOrder(firstLeadId);
            var secondOrderId = await CreateOrder(secondLeadId);
            await AddOrderItem(firstOrderId);
            await AddOrderItem(secondOrderId);
            await new SoftDeleteContactHandler(
                NullLogger<SoftDeleteContactHandler>.Instance,
                new CurrentUserMock(EmployeeId, EmployeeRole.Admin),
                Cache,
                UnitOfWork,
                Repo
            ).Handle(new SoftDeleteContactCommand(contactId), CancellationToken.None);

            await new HardDeleteContactHandler(
                NullLogger<HardDeleteContactHandler>.Instance,
                new CurrentUserMock(EmployeeId, EmployeeRole.Admin),
                Cache,
                UnitOfWork,
                Repo
            ).Handle(new HardDeleteContactCommand(contactId), CancellationToken.None);

            var contactCount = await CountRows(
                "SELECT COUNT(*) FROM sales_Contacts WHERE Id = @id;",
                ("@id", contactId)
            );
            var leadCount = await CountRows(
                "SELECT COUNT(*) FROM sales_Leads WHERE ContactId = @contactId;",
                ("@contactId", contactId)
            );
            var followUpCount = await CountRows(
                """
                SELECT COUNT(*)
                FROM sales_FollowUps
                WHERE LeadId IN (@firstLeadId, @secondLeadId);
                """,
                ("@firstLeadId", firstLeadId),
                ("@secondLeadId", secondLeadId)
            );
            var orderCount = await CountRows(
                """
                SELECT COUNT(*)
                FROM operations_Orders
                WHERE LeadId IN (@firstLeadId, @secondLeadId);
                """,
                ("@firstLeadId", firstLeadId),
                ("@secondLeadId", secondLeadId)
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
            var noCallListCount = await CountRows(
                "SELECT COUNT(*) FROM sales_NoCallList WHERE ContactId = @contactId;",
                ("@contactId", contactId)
            );

            Assert.Multiple(() =>
            {
                Assert.That(contactCount, Is.EqualTo(0));
                Assert.That(leadCount, Is.EqualTo(0));
                Assert.That(followUpCount, Is.EqualTo(0));
                Assert.That(orderCount, Is.EqualTo(0));
                Assert.That(orderItemCount, Is.EqualTo(0));
                Assert.That(noCallListCount, Is.EqualTo(0));
            });
        }

        [Test]
        public async Task SoftDeleteCompany_SoftDeletesCompanyAndAllRelatedContactGraphs()
        {
            var companyId = await Repo.Companies.Create(
                new Company
                {
                    Name = "Cascade Company",
                    Industry = CompanyIndustry.Tech,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );
            var firstContactId = await Repo.Contacts.Create(
                new Contact
                {
                    CompanyId = companyId,
                    Name = "First Contact",
                    Email = "first-contact@test.com",
                    Phone = "111",
                    CreatedBy = EmployeeId,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );
            var secondContactId = await Repo.Contacts.Create(
                new Contact
                {
                    CompanyId = companyId,
                    Name = "Second Contact",
                    Email = "second-contact@test.com",
                    Phone = "222",
                    CreatedBy = EmployeeId,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );

            var firstLeadId = await Repo.Leads.Create(
                new Lead
                {
                    ContactId = firstContactId,
                    SalesRepId = EmployeeId,
                    Status = LeadStatus.Won,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );
            var secondLeadId = await Repo.Leads.Create(
                new Lead
                {
                    ContactId = secondContactId,
                    SalesRepId = EmployeeId,
                    Status = LeadStatus.Won,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );
            await Repo.FollowUps.Create(
                new FollowUp
                {
                    LeadId = firstLeadId,
                    AssignedTo = EmployeeId,
                    DueAt = DateTime.UtcNow.AddDays(1),
                    Notes = "First contact follow-up",
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );
            await Repo.FollowUps.Create(
                new FollowUp
                {
                    LeadId = secondLeadId,
                    AssignedTo = EmployeeId,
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
            await Repo.NoCallList.AddCompanyEntry(
                companyId,
                "Manual company restriction",
                EmployeeId,
                CancellationToken.None
            );
            await Repo.NoCallList.AddContactEntry(
                firstContactId,
                "Manual first contact restriction",
                EmployeeId,
                CancellationToken.None
            );
            await Repo.NoCallList.AddContactEntry(
                secondContactId,
                "Manual second contact restriction",
                EmployeeId,
                CancellationToken.None
            );

            await new SoftDeleteCompanyHandler(
                NullLogger<SoftDeleteCompanyHandler>.Instance,
                new CurrentUserMock(EmployeeId, EmployeeRole.Admin),
                Cache,
                UnitOfWork,
                Repo
            ).Handle(new SoftDeleteCompanyCommand(companyId), CancellationToken.None);

            var visibleCompany = await Repo.Companies.GetById(companyId, CancellationToken.None);
            var visibleContacts = await Repo.Contacts.GetByCompanyId(
                companyId,
                1,
                50,
                null,
                CancellationToken.None
            );
            var visibleFirstLeads = await Repo.Leads.GetByContactId(
                firstContactId,
                1,
                50,
                CancellationToken.None
            );
            var visibleSecondLeads = await Repo.Leads.GetByContactId(
                secondContactId,
                1,
                50,
                CancellationToken.None
            );
            var visibleFirstOrders = await Repo.Orders.GetByLeadId(
                firstLeadId,
                1,
                50,
                CancellationToken.None
            );
            var visibleSecondOrders = await Repo.Orders.GetByLeadId(
                secondLeadId,
                1,
                50,
                CancellationToken.None
            );
            var lingeringCompanyNoCallListEntry = await Repo.NoCallList.GetByCompanyId(
                companyId,
                CancellationToken.None
            );
            var lingeringFirstContactNoCallListEntry = await Repo.NoCallList.GetByContactId(
                firstContactId,
                CancellationToken.None
            );
            var lingeringSecondContactNoCallListEntry = await Repo.NoCallList.GetByContactId(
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
        public async Task HardDeleteCompany_HardDeletesCompanyAndAllRelatedContactGraphs()
        {
            var companyId = await Repo.Companies.Create(
                new Company
                {
                    Name = "Hard Delete Cascade Company",
                    Industry = CompanyIndustry.Tech,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );
            var firstContactId = await Repo.Contacts.Create(
                new Contact
                {
                    CompanyId = companyId,
                    Name = "First Hard Delete Contact",
                    Email = "first-hard-delete-contact@test.com",
                    Phone = "111",
                    CreatedBy = EmployeeId,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );
            var secondContactId = await Repo.Contacts.Create(
                new Contact
                {
                    CompanyId = companyId,
                    Name = "Second Hard Delete Contact",
                    Email = "second-hard-delete-contact@test.com",
                    Phone = "222",
                    CreatedBy = EmployeeId,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );

            var firstLeadId = await Repo.Leads.Create(
                new Lead
                {
                    ContactId = firstContactId,
                    SalesRepId = EmployeeId,
                    Status = LeadStatus.Won,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );
            var secondLeadId = await Repo.Leads.Create(
                new Lead
                {
                    ContactId = secondContactId,
                    SalesRepId = EmployeeId,
                    Status = LeadStatus.Won,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );
            await Repo.FollowUps.Create(
                new FollowUp
                {
                    LeadId = firstLeadId,
                    AssignedTo = EmployeeId,
                    DueAt = DateTime.UtcNow.AddDays(1),
                    Notes = "First hard-delete follow-up",
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );
            await Repo.FollowUps.Create(
                new FollowUp
                {
                    LeadId = secondLeadId,
                    AssignedTo = EmployeeId,
                    DueAt = DateTime.UtcNow.AddDays(1),
                    Notes = "Second hard-delete follow-up",
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );

            var firstOrderId = await CreateOrder(firstLeadId);
            var secondOrderId = await CreateOrder(secondLeadId);
            await AddOrderItem(firstOrderId);
            await AddOrderItem(secondOrderId);
            await Repo.NoCallList.AddCompanyEntry(
                companyId,
                "Manual company restriction",
                EmployeeId,
                CancellationToken.None
            );
            await Repo.NoCallList.AddContactEntry(
                firstContactId,
                "Manual first contact restriction",
                EmployeeId,
                CancellationToken.None
            );
            await Repo.NoCallList.AddContactEntry(
                secondContactId,
                "Manual second contact restriction",
                EmployeeId,
                CancellationToken.None
            );

            await new SoftDeleteCompanyHandler(
                NullLogger<SoftDeleteCompanyHandler>.Instance,
                new CurrentUserMock(EmployeeId, EmployeeRole.Admin),
                Cache,
                UnitOfWork,
                Repo
            ).Handle(new SoftDeleteCompanyCommand(companyId), CancellationToken.None);

            await new HardDeleteCompanyHandler(
                NullLogger<HardDeleteCompanyHandler>.Instance,
                new CurrentUserMock(EmployeeId, EmployeeRole.Admin),
                Cache,
                UnitOfWork,
                Repo
            ).Handle(new HardDeleteCompanyCommand(companyId), CancellationToken.None);

            var companyCount = await CountRows(
                "SELECT COUNT(*) FROM operations_Companies WHERE Id = @id;",
                ("@id", companyId)
            );
            var contactCount = await CountRows(
                "SELECT COUNT(*) FROM sales_Contacts WHERE CompanyId = @companyId;",
                ("@companyId", companyId)
            );
            var leadCount = await CountRows(
                """
                SELECT COUNT(*)
                FROM sales_Leads
                WHERE ContactId IN (@firstContactId, @secondContactId);
                """,
                ("@firstContactId", firstContactId),
                ("@secondContactId", secondContactId)
            );
            var followUpCount = await CountRows(
                """
                SELECT COUNT(*)
                FROM sales_FollowUps
                WHERE LeadId IN (@firstLeadId, @secondLeadId);
                """,
                ("@firstLeadId", firstLeadId),
                ("@secondLeadId", secondLeadId)
            );
            var orderCount = await CountRows(
                """
                SELECT COUNT(*)
                FROM operations_Orders
                WHERE LeadId IN (@firstLeadId, @secondLeadId);
                """,
                ("@firstLeadId", firstLeadId),
                ("@secondLeadId", secondLeadId)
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
            var noCallListCount = await CountRows(
                """
                SELECT COUNT(*)
                FROM sales_NoCallList
                WHERE CompanyId = @companyId
                    OR ContactId IN (@firstContactId, @secondContactId);
                """,
                ("@companyId", companyId),
                ("@firstContactId", firstContactId),
                ("@secondContactId", secondContactId)
            );

            Assert.Multiple(() =>
            {
                Assert.That(companyCount, Is.EqualTo(0));
                Assert.That(contactCount, Is.EqualTo(0));
                Assert.That(leadCount, Is.EqualTo(0));
                Assert.That(followUpCount, Is.EqualTo(0));
                Assert.That(orderCount, Is.EqualTo(0));
                Assert.That(orderItemCount, Is.EqualTo(0));
                Assert.That(noCallListCount, Is.EqualTo(0));
            });
        }

        [Test]
        public async Task HardDeleteEmployee_DeletesOperationalGraphAndDetachesOverseenOrders()
        {
            var deletedEmployeeId = await Repo.Employees.Create(
                new Employee
                {
                    Name = "Deleted Employee Graph",
                    Role = EmployeeRole.SalesRep,
                    PasswordHash = string.Empty,
                    Email = "deleted-employee-graph@test.com",
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );

            var otherEmployeeId = await Repo.Employees.Create(
                new Employee
                {
                    Name = "Other Employee Graph",
                    Role = EmployeeRole.SalesRep,
                    PasswordHash = string.Empty,
                    Email = "other-employee-graph@test.com",
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );
            var companyId = await Repo.Companies.Create(
                new Company
                {
                    Name = "Employee Delete Company",
                    Industry = CompanyIndustry.Tech,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );
            var productId = await Repo.Products.Create(
                new Product
                {
                    Name = "Employee Delete Product",
                    Description = "Used by employee delete test",
                    Price = 100m,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );

            var deletedContactId = await Repo.Contacts.Create(
                new Contact
                {
                    CompanyId = companyId,
                    Name = "Deleted Creator Contact",
                    Email = "deleted-creator-contact@test.com",
                    CreatedBy = deletedEmployeeId,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );
            var otherContactId = await Repo.Contacts.Create(
                new Contact
                {
                    CompanyId = companyId,
                    Name = "Other Creator Contact",
                    Email = "other-creator-contact@test.com",
                    CreatedBy = otherEmployeeId,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );

            var deletedOwnedLeadId = await Repo.Leads.Create(
                new Lead
                {
                    ContactId = otherContactId,
                    SalesRepId = deletedEmployeeId,
                    Status = LeadStatus.Qualified,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );
            var deletedContactLeadId = await Repo.Leads.Create(
                new Lead
                {
                    ContactId = deletedContactId,
                    SalesRepId = otherEmployeeId,
                    Status = LeadStatus.Qualified,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );
            var unaffectedLeadId = await Repo.Leads.Create(
                new Lead
                {
                    ContactId = otherContactId,
                    SalesRepId = otherEmployeeId,
                    Status = LeadStatus.Qualified,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );

            await Repo.FollowUps.Create(
                new FollowUp
                {
                    LeadId = deletedOwnedLeadId,
                    AssignedTo = otherEmployeeId,
                    DueAt = DateTime.UtcNow,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );
            await Repo.FollowUps.Create(
                new FollowUp
                {
                    LeadId = deletedContactLeadId,
                    AssignedTo = otherEmployeeId,
                    DueAt = DateTime.UtcNow,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );
            await Repo.FollowUps.Create(
                new FollowUp
                {
                    LeadId = unaffectedLeadId,
                    AssignedTo = deletedEmployeeId,
                    DueAt = DateTime.UtcNow,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );

            var deletedOwnedOrderId = await Repo.Orders.Create(
                new Order
                {
                    LeadId = deletedOwnedLeadId,
                    SalesRepId = deletedEmployeeId,
                    TotalAmount = 100m,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );
            var deletedContactOrderId = await Repo.Orders.Create(
                new Order
                {
                    LeadId = deletedContactLeadId,
                    SalesRepId = otherEmployeeId,
                    TotalAmount = 100m,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );
            var unaffectedOrderId = await Repo.Orders.Create(
                new Order
                {
                    LeadId = unaffectedLeadId,
                    SalesRepId = otherEmployeeId,
                    OverseenByManagerId = deletedEmployeeId,
                    TotalAmount = 100m,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );
            await Repo.OrderItems.Create(
                new OrderItem
                {
                    OrderId = deletedOwnedOrderId,
                    ProductId = productId,
                    Quantity = 1,
                    UnitPrice = 100m,
                    DiscountPercent = 0,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );
            await Repo.OrderItems.Create(
                new OrderItem
                {
                    OrderId = deletedContactOrderId,
                    ProductId = productId,
                    Quantity = 1,
                    UnitPrice = 100m,
                    DiscountPercent = 0,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );
            await Repo.OrderItems.Create(
                new OrderItem
                {
                    OrderId = unaffectedOrderId,
                    ProductId = productId,
                    Quantity = 1,
                    UnitPrice = 100m,
                    DiscountPercent = 0,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );

            await Repo.NoCallList.AddCompanyEntry(
                companyId,
                "Created by deleted employee",
                deletedEmployeeId,
                CancellationToken.None
            );
            await Repo.NoCallList.AddContactEntry(
                deletedContactId,
                "Contact created by deleted employee",
                otherEmployeeId,
                CancellationToken.None
            );
            await Repo.Analytics.CreateActivityReportEntry(
                "00000000-0000-0000-0000-000000000101",
                deletedEmployeeId,
                otherEmployeeId,
                DateTime.UtcNow.AddDays(-1),
                DateTime.UtcNow,
                CancellationToken.None
            );
            await Repo.Analytics.CreateActivityReportEntry(
                "00000000-0000-0000-0000-000000000102",
                otherEmployeeId,
                deletedEmployeeId,
                DateTime.UtcNow.AddDays(-1),
                DateTime.UtcNow,
                CancellationToken.None
            );
            await Repo.Analytics.UpsertQuarterlyLeaderboard(
                DateTime.UtcNow.Date,
                DateTime.UtcNow.Date.AddMonths(3),
                CancellationToken.None
            );
            await Repo.Employees.Deactivate(deletedEmployeeId, CancellationToken.None);

            await new HardDeleteEmployeeHandler(
                NullLogger<HardDeleteEmployeeHandler>.Instance,
                new CurrentUserMock(otherEmployeeId, EmployeeRole.Admin),
                UnitOfWork,
                Repo,
                Cache
            ).Handle(new HardDeleteEmployeeCommand(deletedEmployeeId), CancellationToken.None);

            var deletedEmployeeRows = await CountRows(
                "SELECT COUNT(*) FROM operations_Employees WHERE Id = @id;",
                ("@id", deletedEmployeeId)
            );
            var deletedContacts = await CountRows(
                "SELECT COUNT(*) FROM sales_Contacts WHERE Id = @id;",
                ("@id", deletedContactId)
            );
            var deletedLeads = await CountRows(
                """
                SELECT COUNT(*)
                FROM sales_Leads
                WHERE Id IN (@firstLeadId, @secondLeadId);
                """,
                ("@firstLeadId", deletedOwnedLeadId),
                ("@secondLeadId", deletedContactLeadId)
            );
            var deletedFollowUps = await CountRows(
                """
                SELECT COUNT(*)
                FROM sales_FollowUps
                WHERE AssignedTo = @deletedEmployeeId
                    OR LeadId IN (@firstLeadId, @secondLeadId);
                """,
                ("@deletedEmployeeId", deletedEmployeeId),
                ("@firstLeadId", deletedOwnedLeadId),
                ("@secondLeadId", deletedContactLeadId)
            );
            var deletedOrders = await CountRows(
                """
                SELECT COUNT(*)
                FROM operations_Orders
                WHERE Id IN (@firstOrderId, @secondOrderId);
                """,
                ("@firstOrderId", deletedOwnedOrderId),
                ("@secondOrderId", deletedContactOrderId)
            );
            var deletedOrderItems = await CountRows(
                """
                SELECT COUNT(*)
                FROM operations_OrderItems
                WHERE OrderId IN (@firstOrderId, @secondOrderId);
                """,
                ("@firstOrderId", deletedOwnedOrderId),
                ("@secondOrderId", deletedContactOrderId)
            );
            var lingeringNoCallListRows = await CountRows(
                """
                SELECT COUNT(*)
                FROM sales_NoCallList
                WHERE CreatedBy = @deletedEmployeeId
                    OR ContactId = @deletedContactId;
                """,
                ("@deletedEmployeeId", deletedEmployeeId),
                ("@deletedContactId", deletedContactId)
            );
            var lingeringActivityReportRows = await CountRows(
                """
                SELECT COUNT(*)
                FROM analytics_ActivityReports
                WHERE EmployeeId = @deletedEmployeeId
                    OR RequestedBy = @deletedEmployeeId;
                """,
                ("@deletedEmployeeId", deletedEmployeeId)
            );
            var lingeringLeaderboardRows = await CountRows(
                """
                SELECT COUNT(*)
                FROM analytics_Leaderboard
                WHERE EmployeeId = @deletedEmployeeId;
                """,
                ("@deletedEmployeeId", deletedEmployeeId)
            );
            var unaffectedOrders = await CountRows(
                "SELECT COUNT(*) FROM operations_Orders WHERE Id = @id;",
                ("@id", unaffectedOrderId)
            );
            var detachedOverseerOrders = await CountRows(
                """
                SELECT COUNT(*)
                FROM operations_Orders
                WHERE Id = @id
                    AND OverseenByManagerId IS NULL;
                """,
                ("@id", unaffectedOrderId)
            );
            var unaffectedOrderItems = await CountRows(
                "SELECT COUNT(*) FROM operations_OrderItems WHERE OrderId = @id;",
                ("@id", unaffectedOrderId)
            );

            Assert.Multiple(() =>
            {
                Assert.That(deletedEmployeeRows, Is.EqualTo(0));
                Assert.That(deletedContacts, Is.EqualTo(0));
                Assert.That(deletedLeads, Is.EqualTo(0));
                Assert.That(deletedFollowUps, Is.EqualTo(0));
                Assert.That(deletedOrders, Is.EqualTo(0));
                Assert.That(deletedOrderItems, Is.EqualTo(0));
                Assert.That(lingeringNoCallListRows, Is.EqualTo(0));
                Assert.That(lingeringActivityReportRows, Is.EqualTo(0));
                Assert.That(lingeringLeaderboardRows, Is.EqualTo(0));
                Assert.That(unaffectedOrders, Is.EqualTo(1));
                Assert.That(detachedOverseerOrders, Is.EqualTo(1));
                Assert.That(unaffectedOrderItems, Is.EqualTo(1));
            });
        }
    }
}
