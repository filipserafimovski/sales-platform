using SalesPlatform.Application.Common.Sorting;
using SalesPlatform.Domain.Entities;
using SalesPlatform.Domain.Enums;
using SalesPlatform.Infrastructure.Data;
using SalesPlatform.Infrastructure.Data.Repositories;

namespace SalesPlatform.Infrastructure.Tests.Repositories
{
    [TestFixture]
    [NonParallelizable]
    public class OrderRepositoryTests
    {
        private DbConnectionFactory _factory = null!;
        private UnitOfWork _unitOfWork = null!;

        private Repository _repository = null!;

        private long _companyId;
        private long _contactId;
        private long _leadId;
        private long _salesRepId;

        [SetUp]
        public async Task SetUp()
        {
            _factory = new DbConnectionFactory("SALESPLATFORM_TEST_DB_CONNECTION");
            _unitOfWork = await UnitOfWork.CreateAsync(_factory);

            _repository = new Repository(_unitOfWork, _factory);

            _companyId = await _repository.Companies.Create(
                new Company { Name = "Order Test Company" },
                CancellationToken.None
            );

            _salesRepId = await _repository.Employees.Create(
                new Employee
                {
                    Name = "John Doe",
                    Email = "john@test.com",
                    PasswordHash = string.Empty,
                    Role = EmployeeRole.SalesRep,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );

            _contactId = await _repository.Contacts.Create(
                new Contact
                {
                    Name = "Alice",
                    Email = "alice@test.com",
                    CompanyId = _companyId,
                    CreatedAt = DateTime.UtcNow,
                    CreatedBy = _salesRepId,
                },
                CancellationToken.None
            );

            _leadId = await _repository.Leads.Create(
                new Lead
                {
                    ContactId = _contactId,
                    SalesRepId = _salesRepId,
                    Status = LeadStatus.Contacted,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );
        }

        [TearDown]
        public async Task TearDown()
        {
            var sql = """
                SET FOREIGN_KEY_CHECKS=0;
                TRUNCATE TABLE operations_OrderItems;
                TRUNCATE TABLE operations_Orders;
                TRUNCATE TABLE sales_Leads;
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
            var order = new Order
            {
                LeadId = _leadId,
                SalesRepId = _salesRepId,
                TotalAmount = 1500m,
                CreatedAt = DateTime.UtcNow,
            };

            var id = await _repository.Orders.Create(order, CancellationToken.None);
            var fetched = await _repository.Orders.GetDtoById(id, CancellationToken.None);

            Assert.Multiple(() =>
            {
                Assert.That(fetched, Is.Not.Null);
                Assert.That(fetched!.LeadName, Is.EqualTo("Alice"));
                Assert.That(fetched.SalesRepName, Is.EqualTo("John Doe"));
                Assert.That(fetched.TotalAmount, Is.EqualTo(1500m));
                Assert.That(fetched.IsLocked, Is.False);
            });
        }

        [Test]
        public async Task GetAll_ReturnsOrders()
        {
            await _repository.Orders.Create(
                new Order
                {
                    LeadId = _leadId,
                    SalesRepId = _salesRepId,
                    TotalAmount = 100m,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );

            await _repository.Orders.Create(
                new Order
                {
                    LeadId = _leadId,
                    SalesRepId = _salesRepId,
                    TotalAmount = 200m,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );

            var orders = await _repository.Orders.GetAll(1, 50, null, CancellationToken.None);

            Assert.Multiple(() =>
            {
                Assert.That(orders.Items, Has.Count.EqualTo(2));
                Assert.That(orders.TotalCount, Is.EqualTo(2));
            });
        }

        [Test]
        public async Task CreateAndUpdateTotalAmount_Works()
        {
            var order = new Order
            {
                LeadId = _leadId,
                SalesRepId = _salesRepId,
                CreatedAt = DateTime.UtcNow,
            };

            var id = await _repository.Orders.Create(order, CancellationToken.None);
            var fetched = await _repository.Orders.GetDtoById(id, CancellationToken.None);

            Assert.Multiple(() =>
            {
                Assert.That(fetched, Is.Not.Null);
                Assert.That(fetched!.LeadName, Is.EqualTo("Alice"));
                Assert.That(fetched.SalesRepName, Is.EqualTo("John Doe"));
                Assert.That(fetched.TotalAmount, Is.EqualTo(0));
            });

            await _repository.Orders.UpdateTotalAmount(id, 1500m, CancellationToken.None);
            var updated = await _repository.Orders.GetById(id, CancellationToken.None);

            Assert.That(updated, Is.Not.Null);
            Assert.That(updated.TotalAmount, Is.EqualTo(1500));
        }

        [Test]
        public async Task SoftDelete_SetsIsDeleted_AndExcludesFromQueries()
        {
            var order = new Order
            {
                LeadId = _leadId,
                SalesRepId = _salesRepId,
                CreatedAt = DateTime.UtcNow,
            };
            var id = await _repository.Orders.Create(order, CancellationToken.None);

            var deletedRows = await _repository.Orders.SoftDelete(id, CancellationToken.None);
            Assert.That(deletedRows, Is.EqualTo(1));

            var fetched = await _repository.Orders.GetById(id, CancellationToken.None);
            Assert.That(fetched, Is.Null);

            var all = await _repository.Orders.GetAll(1, 50, null, CancellationToken.None);
            Assert.That(all.Items.Any(o => o.Id == id), Is.False);
        }

        [Test]
        public async Task GetAll_WithDeletedOnly_ReturnsSoftDeletedOrdersOnly()
        {
            await _repository.Orders.Create(
                new Order
                {
                    LeadId = _leadId,
                    SalesRepId = _salesRepId,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );
            var deletedOrderId = await _repository.Orders.Create(
                new Order
                {
                    LeadId = _leadId,
                    SalesRepId = _salesRepId,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );
            await _repository.Orders.SoftDelete(deletedOrderId, CancellationToken.None);

            var deletedOrders = await _repository.Orders.GetAll(
                1,
                50,
                "Alice",
                CancellationToken.None,
                deletedOnly: true
            );

            Assert.Multiple(() =>
            {
                Assert.That(deletedOrders.Items, Has.Count.EqualTo(1));
                Assert.That(deletedOrders.TotalCount, Is.EqualTo(1));
                Assert.That(deletedOrders.Items[0].Id, Is.EqualTo(deletedOrderId));
            });
        }

        [Test]
        public async Task GetAll_WithSearchAndSort_FiltersAndOrdersOrders()
        {
            await _repository.Orders.Create(
                new Order
                {
                    LeadId = _leadId,
                    SalesRepId = _salesRepId,
                    TotalAmount = 300m,
                    CreatedAt = DateTime.UtcNow.AddMinutes(-2),
                },
                CancellationToken.None
            );
            await _repository.Orders.Create(
                new Order
                {
                    LeadId = _leadId,
                    SalesRepId = _salesRepId,
                    TotalAmount = 100m,
                    CreatedAt = DateTime.UtcNow.AddMinutes(-1),
                },
                CancellationToken.None
            );

            var otherContactId = await _repository.Contacts.Create(
                new Contact
                {
                    Name = "Bob",
                    Email = "bob@test.com",
                    CompanyId = _companyId,
                    CreatedAt = DateTime.UtcNow,
                    CreatedBy = _salesRepId,
                },
                CancellationToken.None
            );
            var otherLeadId = await _repository.Leads.Create(
                new Lead
                {
                    ContactId = otherContactId,
                    SalesRepId = _salesRepId,
                    Status = LeadStatus.Contacted,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );
            await _repository.Orders.Create(
                new Order
                {
                    LeadId = otherLeadId,
                    SalesRepId = _salesRepId,
                    TotalAmount = 50m,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );

            var orders = await _repository.Orders.GetAll(
                1,
                50,
                "Alice",
                CancellationToken.None,
                sortBy: "TotalAmount",
                sortDirection: SortDirection.Asc
            );

            Assert.Multiple(() =>
            {
                Assert.That(
                    orders.Items.Select(o => o.TotalAmount).ToArray(),
                    Is.EqualTo(new[] { 100m, 300m })
                );
                Assert.That(orders.TotalCount, Is.EqualTo(2));
            });
        }

        [Test]
        public async Task GetAll_WithOrderNumberSearch_FindsMatchingOrder()
        {
            await _repository.Orders.Create(
                new Order
                {
                    LeadId = _leadId,
                    SalesRepId = _salesRepId,
                    TotalAmount = 100m,
                    CreatedAt = DateTime.UtcNow.AddMinutes(-1),
                },
                CancellationToken.None
            );
            var matchingOrderId = await _repository.Orders.Create(
                new Order
                {
                    LeadId = _leadId,
                    SalesRepId = _salesRepId,
                    TotalAmount = 200m,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );

            var orders = await _repository.Orders.GetAll(
                1,
                50,
                matchingOrderId.ToString(),
                CancellationToken.None
            );

            Assert.Multiple(() =>
            {
                Assert.That(orders.Items, Has.Count.EqualTo(1));
                Assert.That(orders.TotalCount, Is.EqualTo(1));
                Assert.That(orders.Items[0].Id, Is.EqualTo(matchingOrderId));
            });
        }

        [Test]
        public async Task GetBySalesReps_WithSearchAndSort_FiltersAndOrdersScopedOrders()
        {
            await _repository.Orders.Create(
                new Order
                {
                    LeadId = _leadId,
                    SalesRepId = _salesRepId,
                    TotalAmount = 400m,
                    CreatedAt = DateTime.UtcNow.AddMinutes(-2),
                },
                CancellationToken.None
            );
            await _repository.Orders.Create(
                new Order
                {
                    LeadId = _leadId,
                    SalesRepId = _salesRepId,
                    TotalAmount = 200m,
                    CreatedAt = DateTime.UtcNow.AddMinutes(-1),
                },
                CancellationToken.None
            );

            var otherContactId = await _repository.Contacts.Create(
                new Contact
                {
                    Name = "Carol",
                    Email = "carol@test.com",
                    CompanyId = _companyId,
                    CreatedAt = DateTime.UtcNow,
                    CreatedBy = _salesRepId,
                },
                CancellationToken.None
            );
            var otherLeadId = await _repository.Leads.Create(
                new Lead
                {
                    ContactId = otherContactId,
                    SalesRepId = _salesRepId,
                    Status = LeadStatus.Contacted,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );
            await _repository.Orders.Create(
                new Order
                {
                    LeadId = otherLeadId,
                    SalesRepId = _salesRepId,
                    TotalAmount = 50m,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );

            var orders = await _repository.Orders.GetBySalesReps(
                [_salesRepId],
                1,
                50,
                "Alice",
                CancellationToken.None,
                sortBy: "TotalAmount",
                sortDirection: SortDirection.Desc
            );

            Assert.Multiple(() =>
            {
                Assert.That(
                    orders.Items.Select(o => o.TotalAmount).ToArray(),
                    Is.EqualTo(new[] { 400m, 200m })
                );
                Assert.That(orders.TotalCount, Is.EqualTo(2));
            });
        }

        [Test]
        public async Task GetBySalesReps_WithOrderNumberSearch_FindsMatchingScopedOrder()
        {
            await _repository.Orders.Create(
                new Order
                {
                    LeadId = _leadId,
                    SalesRepId = _salesRepId,
                    TotalAmount = 100m,
                    CreatedAt = DateTime.UtcNow.AddMinutes(-1),
                },
                CancellationToken.None
            );
            var matchingOrderId = await _repository.Orders.Create(
                new Order
                {
                    LeadId = _leadId,
                    SalesRepId = _salesRepId,
                    TotalAmount = 200m,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );

            var orders = await _repository.Orders.GetBySalesReps(
                [_salesRepId],
                1,
                50,
                matchingOrderId.ToString(),
                CancellationToken.None
            );

            Assert.Multiple(() =>
            {
                Assert.That(orders.Items, Has.Count.EqualTo(1));
                Assert.That(orders.TotalCount, Is.EqualTo(1));
                Assert.That(orders.Items[0].Id, Is.EqualTo(matchingOrderId));
            });
        }

        [Test]
        public async Task Restore_RestoresSoftDeletedOrder()
        {
            var orderId = await _repository.Orders.Create(
                new Order
                {
                    LeadId = _leadId,
                    SalesRepId = _salesRepId,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );
            await _repository.Orders.SoftDelete(orderId, CancellationToken.None);

            var affectedRows = await _repository.Orders.Restore(orderId, CancellationToken.None);
            var restored = await _repository.Orders.GetById(orderId, CancellationToken.None);

            Assert.Multiple(() =>
            {
                Assert.That(affectedRows, Is.EqualTo(1));
                Assert.That(restored, Is.Not.Null);
                Assert.That(restored!.LeadId, Is.EqualTo(_leadId));
            });
        }

        [Test]
        public async Task HardDelete_RemovesSoftDeletedOrderOnly()
        {
            var activeOrderId = await _repository.Orders.Create(
                new Order
                {
                    LeadId = _leadId,
                    SalesRepId = _salesRepId,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );
            var deletedOrderId = await _repository.Orders.Create(
                new Order
                {
                    LeadId = _leadId,
                    SalesRepId = _salesRepId,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );
            await _repository.Orders.SoftDelete(deletedOrderId, CancellationToken.None);

            var activeRows = await _repository.Orders.HardDelete(
                activeOrderId,
                CancellationToken.None
            );
            var deletedRows = await _repository.Orders.HardDelete(
                deletedOrderId,
                CancellationToken.None
            );
            var activeOrder = await _repository.Orders.GetById(
                activeOrderId,
                CancellationToken.None
            );
            var deletedOrder = await _repository.Orders.GetById(
                deletedOrderId,
                CancellationToken.None,
                deletedOnly: true
            );

            Assert.Multiple(() =>
            {
                Assert.That(activeRows, Is.EqualTo(0));
                Assert.That(deletedRows, Is.EqualTo(1));
                Assert.That(activeOrder, Is.Not.Null);
                Assert.That(deletedOrder, Is.Null);
            });
        }

        [Test]
        public async Task ExistsForLead_IgnoresDeletedOrders()
        {
            var order = new Order
            {
                LeadId = _leadId,
                SalesRepId = _salesRepId,
                CreatedAt = DateTime.UtcNow,
            };
            var id = await _repository.Orders.Create(order, CancellationToken.None);

            Assert.That(
                await _repository.Orders.ExistsForLead(_leadId, CancellationToken.None),
                Is.True
            );

            await _repository.Orders.SoftDelete(id, CancellationToken.None);
            Assert.That(
                await _repository.Orders.ExistsForLead(_leadId, CancellationToken.None),
                Is.False
            );
        }

        [Test]
        public async Task GetBySalesReps_ExcludesDeletedOrders()
        {
            var order1 = new Order
            {
                LeadId = _leadId,
                SalesRepId = _salesRepId,
                CreatedAt = DateTime.UtcNow,
            };
            var id1 = await _repository.Orders.Create(order1, CancellationToken.None);

            var order2 = new Order
            {
                LeadId = _leadId,
                SalesRepId = _salesRepId,
                CreatedAt = DateTime.UtcNow,
            };
            var id2 = await _repository.Orders.Create(order2, CancellationToken.None);
            await _repository.Orders.SoftDelete(id2, CancellationToken.None);

            var list = await _repository.Orders.GetBySalesReps(
                [_salesRepId],
                1,
                50,
                null,
                CancellationToken.None
            );
            Assert.Multiple(() =>
            {
                Assert.That(list.Items.Any(o => o.Id == id2), Is.False);
                Assert.That(list.Items.Any(o => o.Id == id1), Is.True);
                Assert.That(list.TotalCount, Is.EqualTo(1));
            });
        }

        [Test]
        public async Task UpdateTotalAmount_IgnoresDeletedOrder()
        {
            var order = new Order
            {
                LeadId = _leadId,
                SalesRepId = _salesRepId,
                CreatedAt = DateTime.UtcNow,
            };

            var id = await _repository.Orders.Create(order, CancellationToken.None);

            await _repository.Orders.SoftDelete(id, CancellationToken.None);

            var rows = await _repository.Orders.UpdateTotalAmount(id, 999m, CancellationToken.None);

            Assert.That(rows, Is.EqualTo(0));
        }

        [Test]
        public async Task UpdateLockState_Works_And_IgnoresDeletedOrder()
        {
            var order = new Order
            {
                LeadId = _leadId,
                SalesRepId = _salesRepId,
                CreatedAt = DateTime.UtcNow,
            };

            var id = await _repository.Orders.Create(order, CancellationToken.None);

            var lockedRows = await _repository.Orders.UpdateLockState(
                id,
                true,
                CancellationToken.None
            );
            var locked = await _repository.Orders.GetById(id, CancellationToken.None);

            Assert.Multiple(() =>
            {
                Assert.That(lockedRows, Is.EqualTo(1));
                Assert.That(locked, Is.Not.Null);
                Assert.That(locked!.IsLocked, Is.True);
            });

            await _repository.Orders.SoftDelete(id, CancellationToken.None);
            var deletedRows = await _repository.Orders.UpdateLockState(
                id,
                false,
                CancellationToken.None
            );

            Assert.That(deletedRows, Is.EqualTo(0));
        }

        [Test]
        public async Task GetAll_ReturnsRequestedPageOnly()
        {
            for (var i = 0; i < 3; i++)
            {
                await _repository.Orders.Create(
                    new Order
                    {
                        LeadId = _leadId,
                        SalesRepId = _salesRepId,
                        TotalAmount = 100 + i,
                        CreatedAt = DateTime.UtcNow.AddMinutes(i),
                    },
                    CancellationToken.None
                );
            }

            var page = await _repository.Orders.GetAll(2, 1, null, CancellationToken.None);

            Assert.Multiple(() =>
            {
                Assert.That(page.Items, Has.Count.EqualTo(1));
                Assert.That(page.TotalCount, Is.EqualTo(3));
                Assert.That(page.Page, Is.EqualTo(2));
                Assert.That(page.PageSize, Is.EqualTo(1));
                Assert.That(page.TotalPages, Is.EqualTo(3));
            });
        }
    }
}
