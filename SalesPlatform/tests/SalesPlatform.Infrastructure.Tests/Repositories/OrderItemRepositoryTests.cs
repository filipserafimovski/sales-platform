using SalesPlatform.Application.Orders.Helpers;
using SalesPlatform.Domain.Entities;
using SalesPlatform.Domain.Enums;
using SalesPlatform.Infrastructure.Data;
using SalesPlatform.Infrastructure.Data.Repositories;

namespace SalesPlatform.Infrastructure.Tests.Repositories;

[TestFixture]
[NonParallelizable]
public class OrderItemRepositoryTests
{
    private DbConnectionFactory _factory = null!;
    private UnitOfWork _unitOfWork = null!;

    private OrderItemRepository _orderItemsRepo = null!;
    private OrderRepository _ordersRepo = null!;
    private CompanyRepository _companiesRepo = null!;
    private ContactRepository _contactsRepo = null!;
    private LeadRepository _leadsRepo = null!;
    private EmployeeRepository _employeesRepo = null!;
    private ProductRepository _productsRepo = null!;

    private long _orderId;
    private long _productId;

    [SetUp]
    public async Task SetUp()
    {
        _factory = new DbConnectionFactory("SALESPLATFORM_TEST_DB_CONNECTION");
        _unitOfWork = await UnitOfWork.CreateAsync(_factory);

        _companiesRepo = new CompanyRepository(_unitOfWork);
        _contactsRepo = new ContactRepository(_unitOfWork);
        _leadsRepo = new LeadRepository(_unitOfWork);
        _employeesRepo = new EmployeeRepository(_unitOfWork);
        _productsRepo = new ProductRepository(_unitOfWork);
        _ordersRepo = new OrderRepository(_unitOfWork);
        _orderItemsRepo = new OrderItemRepository(_unitOfWork);

        var companyId = await _companiesRepo.Create(
            new Company { Name = "OrderItem Test Company" },
            CancellationToken.None
        );

        var salesRepId = await _employeesRepo.Create(
            new Employee
            {
                Name = "Jane Doe",
                Email = "jane@test.com",
                PasswordHash = string.Empty,
                Role = EmployeeRole.SalesRep,
                CreatedAt = DateTime.UtcNow,
            },
            CancellationToken.None
        );

        var contactId = await _contactsRepo.Create(
            new Contact
            {
                CompanyId = companyId,
                Name = "Test Contact",
                Email = "contact@test.com",
                CreatedAt = DateTime.UtcNow,
                CreatedBy = salesRepId,
            },
            CancellationToken.None
        );

        var leadId = await _leadsRepo.Create(
            new Lead
            {
                ContactId = contactId,
                SalesRepId = salesRepId,
                Status = LeadStatus.Qualified,
                CreatedAt = DateTime.UtcNow,
            },
            CancellationToken.None
        );

        _productId = await _productsRepo.Create(
            new Product
            {
                Name = "Test Product",
                Price = 50m,
                CreatedAt = DateTime.UtcNow,
            },
            CancellationToken.None
        );

        _orderId = await _ordersRepo.Create(
            new Order
            {
                LeadId = leadId,
                SalesRepId = salesRepId,
                TotalAmount = 0m, // derived later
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
            TRUNCATE TABLE operations_Products;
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
    public async Task CreateAndGetByOrderId_Works()
    {
        await _orderItemsRepo.Create(
            new OrderItem
            {
                OrderId = _orderId,
                ProductId = _productId,
                Quantity = 2,
                UnitPrice = 50m,
                DiscountPercent = 0,
                CreatedAt = DateTime.UtcNow,
            },
            CancellationToken.None
        );

        var items = await _orderItemsRepo.GetByOrderId(_orderId, CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(items, Has.Count.EqualTo(1));
            Assert.That(items[0].ProductName, Is.EqualTo("Test Product"));
            Assert.That(items[0].Quantity, Is.EqualTo(2));
        });
    }

    [Test]
    public async Task CreateOrderItems_UpdatesComputedTotalCorrectly()
    {
        var item1 = new OrderItem
        {
            OrderId = _orderId,
            ProductId = _productId,
            Quantity = 2,
            UnitPrice = 50m,
            DiscountPercent = 0,
            CreatedAt = DateTime.UtcNow,
        };

        var item2 = new OrderItem
        {
            OrderId = _orderId,
            ProductId = _productId,
            Quantity = 1,
            UnitPrice = 100m,
            DiscountPercent = 10,
            CreatedAt = DateTime.UtcNow,
        };

        await _orderItemsRepo.Create(item1, CancellationToken.None);
        await _orderItemsRepo.Create(item2, CancellationToken.None);

        var items = await _orderItemsRepo.GetByOrderId(_orderId, CancellationToken.None);

        var total = OrderTotalCalculator.ComputeTotal(items);

        Assert.That(total, Is.EqualTo(190m));
    }

    [Test]
    public async Task DeleteOrderItem_RecomputesTotalCorrectly()
    {
        var id1 = await _orderItemsRepo.Create(
            new OrderItem
            {
                OrderId = _orderId,
                ProductId = _productId,
                Quantity = 2,
                UnitPrice = 50m,
                DiscountPercent = 0,
                CreatedAt = DateTime.UtcNow,
            },
            CancellationToken.None
        );

        await _orderItemsRepo.Create(
            new OrderItem
            {
                OrderId = _orderId,
                ProductId = _productId,
                Quantity = 1,
                UnitPrice = 100m,
                DiscountPercent = 0,
                CreatedAt = DateTime.UtcNow,
            },
            CancellationToken.None
        );

        await _orderItemsRepo.Delete(id1, CancellationToken.None);

        var items = await _orderItemsRepo.GetByOrderId(_orderId, CancellationToken.None);

        var total = OrderTotalCalculator.ComputeTotal(items);

        Assert.That(total, Is.EqualTo(100m));
    }

    [Test]
    public async Task DeleteByOrderId_RemovesAllItems()
    {
        await _orderItemsRepo.Create(
            new OrderItem
            {
                OrderId = _orderId,
                ProductId = _productId,
                Quantity = 1,
                UnitPrice = 50m,
                DiscountPercent = 0,
                CreatedAt = DateTime.UtcNow,
            },
            CancellationToken.None
        );

        await _orderItemsRepo.DeleteByOrderId(_orderId, CancellationToken.None);

        var items = await _orderItemsRepo.GetByOrderId(_orderId, CancellationToken.None);

        Assert.That(items, Is.Empty);
    }

    [Test]
    public async Task GetByOrderId_ReturnsItemsOrderedByCreatedAt()
    {
        var first = new OrderItem
        {
            OrderId = _orderId,
            ProductId = _productId,
            Quantity = 1,
            UnitPrice = 10m,
            DiscountPercent = 0,
            CreatedAt = DateTime.UtcNow.AddMinutes(-10),
        };

        var second = new OrderItem
        {
            OrderId = _orderId,
            ProductId = _productId,
            Quantity = 1,
            UnitPrice = 20m,
            DiscountPercent = 0,
            CreatedAt = DateTime.UtcNow,
        };

        await _orderItemsRepo.Create(second, CancellationToken.None);
        await _orderItemsRepo.Create(first, CancellationToken.None);

        var items = await _orderItemsRepo.GetByOrderId(_orderId, CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(items[0].UnitPrice, Is.EqualTo(10m));
            Assert.That(items[1].UnitPrice, Is.EqualTo(20m));
        });
    }
}
