using Microsoft.Extensions.Logging;
using Moq;
using SalesPlatform.Application.Abstractions.Auth;
using SalesPlatform.Application.Abstractions.Caching;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Application.OrderItems.Commands;
using SalesPlatform.Application.OrderItems.DTOs;
using SalesPlatform.Application.OrderItems.Handlers;
using SalesPlatform.Application.OrderItems.Queries;
using SalesPlatform.Domain.Entities;
using SalesPlatform.Domain.Enums;

namespace SalesPlatform.Application.Tests.OrderItems
{
    [TestFixture]
    public class OrderItemHandlersTests
    {
        private Mock<ICurrentUser> _currentUser = null!;

        private Mock<ICache> _cache = null!;

        private Mock<IRepository> _repo = null!;
        private Mock<IOrderItemRepository> _orderItemRepo = null!;
        private Mock<IOrderRepository> _orderRepo = null!;
        private Mock<IEmployeeRepository> _employeeRepo = null!;
        private Mock<IProductRepository> _productRepo = null!;

        private CreateOrderItemHandler _createHandler = null!;
        private GetOrderItemsByOrderIdHandler _getByOrderIdHandler = null!;
        private HardDeleteOrderItemsByOrderIdHandler _deleteByOrderIdHandler = null!;
        private HardDeleteOrderItemHandler _deleteHandler = null!;

        [SetUp]
        public void SetUp()
        {
            _currentUser = new Mock<ICurrentUser>();

            _cache = new Mock<ICache>();

            _currentUser.SetupGet(x => x.Role).Returns(EmployeeRole.Admin);
            _currentUser.SetupGet(x => x.EmployeeId).Returns(1);

            _repo = new Mock<IRepository>();
            _orderItemRepo = new Mock<IOrderItemRepository>();
            _orderRepo = new Mock<IOrderRepository>();
            _employeeRepo = new Mock<IEmployeeRepository>();
            _productRepo = new Mock<IProductRepository>();

            _repo.SetupGet(x => x.OrderItems).Returns(_orderItemRepo.Object);
            _repo.SetupGet(x => x.Orders).Returns(_orderRepo.Object);
            _repo.SetupGet(x => x.Employees).Returns(_employeeRepo.Object);
            _repo.SetupGet(x => x.Products).Returns(_productRepo.Object);

            _orderItemRepo
                .Setup(x => x.Create(It.IsAny<OrderItem>(), CancellationToken.None))
                .ReturnsAsync(555L);

            _orderItemRepo.Setup(x => x.GetByOrderId(10, CancellationToken.None)).ReturnsAsync([]);

            _createHandler = new CreateOrderItemHandler(
                new Mock<ILogger<CreateOrderItemHandler>>().Object,
                _currentUser.Object,
                MockHelpers.MockUnitOfWork(),
                _repo.Object,
                _cache.Object
            );

            _getByOrderIdHandler = new GetOrderItemsByOrderIdHandler(
                new Mock<ILogger<GetOrderItemsByOrderIdHandler>>().Object,
                _currentUser.Object,
                _repo.Object
            );

            _deleteByOrderIdHandler = new HardDeleteOrderItemsByOrderIdHandler(
                new Mock<ILogger<HardDeleteOrderItemsByOrderIdHandler>>().Object,
                _currentUser.Object,
                MockHelpers.MockUnitOfWork(),
                _repo.Object,
                _cache.Object
            );

            _deleteHandler = new HardDeleteOrderItemHandler(
                new Mock<ILogger<HardDeleteOrderItemHandler>>().Object,
                _currentUser.Object,
                MockHelpers.MockUnitOfWork(),
                _repo.Object,
                _cache.Object
            );
        }

        [Test]
        public async Task CreateOrderItem_ReturnsId_WhenAuthorized()
        {
            var order = new Order { Id = 10, SalesRepId = 2 };
            _orderRepo.Setup(x => x.GetById(10, CancellationToken.None)).ReturnsAsync(order);

            _employeeRepo
                .Setup(x =>
                    x.IsManagedBy(It.IsAny<long>(), It.IsAny<long>(), CancellationToken.None)
                )
                .ReturnsAsync(false);

            _employeeRepo
                .Setup(x => x.GetById(2, CancellationToken.None))
                .ReturnsAsync(new Employee() { Id = 2, CurrentProductId = 20 });

            _productRepo
                .Setup(x => x.GetById(20, CancellationToken.None))
                .ReturnsAsync(
                    new Product
                    {
                        Id = 20,
                        Name = "",
                        Description = "",
                        Price = 20m,
                    }
                );

            var command = new CreateOrderItemCommand(
                OrderId: 10,
                ProductId: 20,
                Quantity: 3,
                DiscountPercent: 10
            );

            var result = await _createHandler.Handle(command, CancellationToken.None);

            Assert.That(result, Is.EqualTo(555L));
        }

        [Test]
        public void CreateOrderItem_Throws_When_User_Cannot_View_Order()
        {
            _currentUser.SetupGet(x => x.Role).Returns(EmployeeRole.SalesRep);
            _currentUser.SetupGet(x => x.EmployeeId).Returns(99);

            var order = new Order { Id = 10, SalesRepId = 2 };
            _orderRepo.Setup(x => x.GetById(10, CancellationToken.None)).ReturnsAsync(order);

            _employeeRepo
                .Setup(x =>
                    x.IsManagedBy(It.IsAny<long>(), It.IsAny<long>(), CancellationToken.None)
                )
                .ReturnsAsync(false);

            _employeeRepo
                .Setup(x => x.GetById(2, CancellationToken.None))
                .ReturnsAsync(new Employee { Id = 2, CurrentProductId = 20 });

            _productRepo
                .Setup(x => x.GetById(20, CancellationToken.None))
                .ReturnsAsync(
                    new Product
                    {
                        Id = 20,
                        Name = "",
                        Description = "",
                        Price = 20m,
                    }
                );

            var command = new CreateOrderItemCommand(10, 20, 1, 0);

            Assert.ThrowsAsync<ForbiddenException>(() =>
                _createHandler.Handle(command, CancellationToken.None)
            );
        }

        [Test]
        public void CreateOrderItem_Throws_When_Order_Locked()
        {
            var order = new Order
            {
                Id = 10,
                SalesRepId = 2,
                IsLocked = true,
            };
            _orderRepo.Setup(x => x.GetById(10, CancellationToken.None)).ReturnsAsync(order);
            _employeeRepo
                .Setup(x => x.GetById(2, CancellationToken.None))
                .ReturnsAsync(new Employee { Id = 2, CurrentProductId = 20 });
            _productRepo
                .Setup(x => x.GetById(20, CancellationToken.None))
                .ReturnsAsync(
                    new Product
                    {
                        Id = 20,
                        Name = "",
                        Description = "",
                        Price = 20m,
                    }
                );

            Assert.ThrowsAsync<ForbiddenException>(() =>
                _createHandler.Handle(
                    new CreateOrderItemCommand(10, 20, 1, 0),
                    CancellationToken.None
                )
            );

            _orderItemRepo.Verify(
                x => x.Create(It.IsAny<OrderItem>(), CancellationToken.None),
                Times.Never
            );
        }

        [Test]
        public void CreateOrderItem_Throws_When_Manager_Can_View_But_Is_Not_Owner()
        {
            _currentUser.SetupGet(x => x.Role).Returns(EmployeeRole.SalesManager);
            _currentUser.SetupGet(x => x.EmployeeId).Returns(5);

            var order = new Order { Id = 10, SalesRepId = 2 };
            _orderRepo.Setup(x => x.GetById(10, CancellationToken.None)).ReturnsAsync(order);
            _employeeRepo
                .Setup(x => x.IsManagedBy(2, 5, CancellationToken.None))
                .ReturnsAsync(true);
            _employeeRepo
                .Setup(x => x.GetById(2, CancellationToken.None))
                .ReturnsAsync(new Employee { Id = 2, CurrentProductId = 20 });
            _productRepo
                .Setup(x => x.GetById(20, CancellationToken.None))
                .ReturnsAsync(
                    new Product
                    {
                        Id = 20,
                        Name = "",
                        Description = "",
                        Price = 20m,
                    }
                );

            Assert.ThrowsAsync<ForbiddenException>(() =>
                _createHandler.Handle(
                    new CreateOrderItemCommand(10, 20, 1, 0),
                    CancellationToken.None
                )
            );

            _orderItemRepo.Verify(
                x => x.Create(It.IsAny<OrderItem>(), CancellationToken.None),
                Times.Never
            );
        }

        [Test]
        public async Task GetOrderItemsByOrderId_ReturnsItems_WhenAuthorized()
        {
            var order = new Order { Id = 10, SalesRepId = 2 };
            _orderRepo.Setup(x => x.GetById(10, CancellationToken.None)).ReturnsAsync(order);

            var items = new List<OrderItemDto>
            {
                new()
                {
                    Id = 1,
                    ProductName = "Product 1",
                    Quantity = 2,
                },
                new()
                {
                    Id = 2,
                    ProductName = "Product 2",
                    Quantity = 1,
                },
            };

            _orderItemRepo
                .Setup(x => x.GetByOrderId(10, CancellationToken.None))
                .ReturnsAsync(items);

            var result = await _getByOrderIdHandler.Handle(
                new GetOrderItemsByOrderIdQuery(10),
                CancellationToken.None
            );

            Assert.Multiple(() =>
            {
                Assert.That(result, Has.Count.EqualTo(2));
            });
        }

        [Test]
        public void GetOrderItemsByOrderId_Throws_When_Unauthorized()
        {
            _currentUser.SetupGet(x => x.Role).Returns(EmployeeRole.SalesRep);
            _currentUser.SetupGet(x => x.EmployeeId).Returns(99);

            var order = new Order { Id = 10, SalesRepId = 2 };
            _orderRepo.Setup(x => x.GetById(10, CancellationToken.None)).ReturnsAsync(order);

            _employeeRepo
                .Setup(x =>
                    x.IsManagedBy(It.IsAny<long>(), It.IsAny<long>(), CancellationToken.None)
                )
                .ReturnsAsync(false);

            Assert.ThrowsAsync<ForbiddenException>(() =>
                _getByOrderIdHandler.Handle(
                    new GetOrderItemsByOrderIdQuery(10),
                    CancellationToken.None
                )
            );
        }

        [Test]
        public async Task DeleteOrderItemsByOrderId_Deletes_WhenAuthorized()
        {
            var order = new Order { Id = 10, SalesRepId = 2 };

            _orderRepo.Setup(x => x.GetById(10, CancellationToken.None)).ReturnsAsync(order);

            _employeeRepo
                .Setup(x => x.GetById(2, CancellationToken.None))
                .ReturnsAsync(new Employee() { Id = 2 });

            await _deleteByOrderIdHandler.Handle(
                new HardDeleteOrderItemsByOrderIdCommand(10),
                CancellationToken.None
            );

            _orderItemRepo.Verify(
                x => x.HardDeleteByOrderId(10, CancellationToken.None),
                Times.Once
            );
        }

        [Test]
        public void DeleteOrderItemsByOrderId_Throws_When_Unauthorized()
        {
            _currentUser.SetupGet(x => x.Role).Returns(EmployeeRole.SalesRep);
            _currentUser.SetupGet(x => x.EmployeeId).Returns(99);

            var order = new Order { Id = 10, SalesRepId = 2 };
            _orderRepo.Setup(x => x.GetById(10, CancellationToken.None)).ReturnsAsync(order);

            _employeeRepo
                .Setup(x =>
                    x.IsManagedBy(It.IsAny<long>(), It.IsAny<long>(), CancellationToken.None)
                )
                .ReturnsAsync(false);

            Assert.ThrowsAsync<ForbiddenException>(() =>
                _deleteByOrderIdHandler.Handle(
                    new HardDeleteOrderItemsByOrderIdCommand(10),
                    CancellationToken.None
                )
            );
        }

        [Test]
        public void DeleteOrderItemsByOrderId_Throws_When_Order_Locked()
        {
            var order = new Order
            {
                Id = 10,
                SalesRepId = 2,
                IsLocked = true,
            };
            _orderRepo.Setup(x => x.GetById(10, CancellationToken.None)).ReturnsAsync(order);

            Assert.ThrowsAsync<ForbiddenException>(() =>
                _deleteByOrderIdHandler.Handle(
                    new HardDeleteOrderItemsByOrderIdCommand(10),
                    CancellationToken.None
                )
            );

            _orderItemRepo.Verify(
                x => x.HardDeleteByOrderId(10, CancellationToken.None),
                Times.Never
            );
        }

        [Test]
        public void DeleteOrderItemsByOrderId_Throws_When_Manager_Can_View_But_Is_Not_Owner()
        {
            _currentUser.SetupGet(x => x.Role).Returns(EmployeeRole.SalesManager);
            _currentUser.SetupGet(x => x.EmployeeId).Returns(5);

            var order = new Order { Id = 10, SalesRepId = 2 };
            _orderRepo.Setup(x => x.GetById(10, CancellationToken.None)).ReturnsAsync(order);
            _employeeRepo
                .Setup(x => x.IsManagedBy(2, 5, CancellationToken.None))
                .ReturnsAsync(true);

            Assert.ThrowsAsync<ForbiddenException>(() =>
                _deleteByOrderIdHandler.Handle(
                    new HardDeleteOrderItemsByOrderIdCommand(10),
                    CancellationToken.None
                )
            );

            _orderItemRepo.Verify(
                x => x.HardDeleteByOrderId(10, CancellationToken.None),
                Times.Never
            );
        }

        [Test]
        public void CreateOrderItem_InvalidQuantity_Throws()
        {
            var command = new CreateOrderItemCommand(
                OrderId: 1,
                ProductId: 1,
                Quantity: 0,
                DiscountPercent: 0
            );

            _orderRepo
                .Setup(x => x.GetById(1, CancellationToken.None))
                .ReturnsAsync(new Order { Id = 1, SalesRepId = 1 });
            _productRepo
                .Setup(x => x.GetById(1, CancellationToken.None))
                .ReturnsAsync(
                    new Product
                    {
                        Id = 1,
                        Name = "",
                        Description = "",
                        Price = 20m,
                    }
                );
            _employeeRepo
                .Setup(x => x.GetById(1, CancellationToken.None))
                .ReturnsAsync(new Employee { Id = 1 });

            Assert.ThrowsAsync<ArgumentException>(() =>
                _createHandler.Handle(command, CancellationToken.None)
            );

            _orderItemRepo.Verify(
                x => x.Create(It.IsAny<OrderItem>(), CancellationToken.None),
                Times.Never
            );
        }

        [Test]
        public void CreateOrderItem_InvalidDiscountForQuantity_Throws()
        {
            var command = new CreateOrderItemCommand(
                OrderId: 1,
                ProductId: 1,
                Quantity: 1,
                DiscountPercent: 5
            );

            _orderRepo
                .Setup(x => x.GetById(1, CancellationToken.None))
                .ReturnsAsync(new Order() { Id = 1, SalesRepId = 1 });
            _productRepo
                .Setup(x => x.GetById(1, CancellationToken.None))
                .ReturnsAsync(
                    new Product
                    {
                        Id = 1,
                        Name = "",
                        Description = "",
                        Price = 20m,
                    }
                );

            _employeeRepo
                .Setup(x => x.GetById(1, CancellationToken.None))
                .ReturnsAsync(new Employee { Id = 1 });

            Assert.ThrowsAsync<ArgumentException>(() =>
                _createHandler.Handle(command, CancellationToken.None)
            );

            _orderItemRepo.Verify(
                x => x.Create(It.IsAny<OrderItem>(), CancellationToken.None),
                Times.Never
            );
        }

        [Test]
        public async Task HardDeleteOrderItem_Deletes_WhenAuthorized()
        {
            var order = new Order { Id = 10, SalesRepId = 2 };

            _orderRepo.Setup(x => x.GetById(10, CancellationToken.None)).ReturnsAsync(order);

            _orderItemRepo
                .Setup(x => x.GetById(10, CancellationToken.None))
                .ReturnsAsync(new OrderItem() { Id = 10, OrderId = 10 });

            _employeeRepo
                .Setup(x => x.GetById(2, CancellationToken.None))
                .ReturnsAsync(new Employee() { Id = 2 });

            await _deleteHandler.Handle(new HardDeleteOrderItemCommand(10), CancellationToken.None);

            _orderItemRepo.Verify(x => x.HardDelete(10, CancellationToken.None), Times.Once);
        }

        [Test]
        public void HardDeleteOrderItem_Throws_When_Unauthorized()
        {
            _currentUser.SetupGet(x => x.Role).Returns(EmployeeRole.SalesRep);
            _currentUser.SetupGet(x => x.EmployeeId).Returns(99);

            var order = new Order { Id = 10, SalesRepId = 2 };
            _orderRepo.Setup(x => x.GetById(10, CancellationToken.None)).ReturnsAsync(order);

            _employeeRepo
                .Setup(x =>
                    x.IsManagedBy(It.IsAny<long>(), It.IsAny<long>(), CancellationToken.None)
                )
                .ReturnsAsync(false);

            _orderItemRepo
                .Setup(x => x.GetById(10, CancellationToken.None))
                .ReturnsAsync(new OrderItem() { Id = 10, OrderId = 10 });

            Assert.ThrowsAsync<ForbiddenException>(() =>
                _deleteHandler.Handle(new HardDeleteOrderItemCommand(10), CancellationToken.None)
            );
        }

        [Test]
        public void HardDeleteOrderItem_Throws_When_Order_Locked()
        {
            var order = new Order
            {
                Id = 10,
                SalesRepId = 2,
                IsLocked = true,
            };
            _orderRepo.Setup(x => x.GetById(10, CancellationToken.None)).ReturnsAsync(order);
            _orderItemRepo
                .Setup(x => x.GetById(10, CancellationToken.None))
                .ReturnsAsync(new OrderItem { Id = 10, OrderId = 10 });

            Assert.ThrowsAsync<ForbiddenException>(() =>
                _deleteHandler.Handle(new HardDeleteOrderItemCommand(10), CancellationToken.None)
            );

            _orderItemRepo.Verify(x => x.HardDelete(10, CancellationToken.None), Times.Never);
        }

        [Test]
        public void HardDeleteOrderItem_Throws_When_Manager_Can_View_But_Is_Not_Owner()
        {
            _currentUser.SetupGet(x => x.Role).Returns(EmployeeRole.SalesManager);
            _currentUser.SetupGet(x => x.EmployeeId).Returns(5);

            var order = new Order { Id = 10, SalesRepId = 2 };
            _orderRepo.Setup(x => x.GetById(10, CancellationToken.None)).ReturnsAsync(order);
            _employeeRepo
                .Setup(x => x.IsManagedBy(2, 5, CancellationToken.None))
                .ReturnsAsync(true);
            _orderItemRepo
                .Setup(x => x.GetById(10, CancellationToken.None))
                .ReturnsAsync(new OrderItem { Id = 10, OrderId = 10 });

            Assert.ThrowsAsync<ForbiddenException>(() =>
                _deleteHandler.Handle(new HardDeleteOrderItemCommand(10), CancellationToken.None)
            );

            _orderItemRepo.Verify(x => x.HardDelete(10, CancellationToken.None), Times.Never);
        }

        [Test]
        public async Task CreateOrderItem_Allows_Product_Not_Assigned_To_SalesRep()
        {
            var order = new Order { Id = 10, SalesRepId = 2 };

            _orderRepo.Setup(x => x.GetById(10, CancellationToken.None)).ReturnsAsync(order);

            _employeeRepo
                .Setup(x => x.GetById(2, CancellationToken.None))
                .ReturnsAsync(new Employee { Id = 2, CurrentProductId = 999 });

            _productRepo
                .Setup(x => x.GetById(20, CancellationToken.None))
                .ReturnsAsync(
                    new Product
                    {
                        Id = 20,
                        Name = "",
                        Description = "",
                        Price = 50m,
                    }
                );

            _employeeRepo
                .Setup(x =>
                    x.IsManagedBy(It.IsAny<long>(), It.IsAny<long>(), CancellationToken.None)
                )
                .ReturnsAsync(false);

            var command = new CreateOrderItemCommand(
                OrderId: 10,
                ProductId: 20,
                Quantity: 1,
                DiscountPercent: 0
            );

            await _createHandler.Handle(command, CancellationToken.None);

            _orderItemRepo.Verify(
                x => x.Create(It.IsAny<OrderItem>(), CancellationToken.None),
                Times.Once
            );
        }
    }
}
