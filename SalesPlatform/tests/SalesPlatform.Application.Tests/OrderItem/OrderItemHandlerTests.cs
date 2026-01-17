using Moq;
using SalesPlatform.Domain.Enums;
using SalesPlatform.Domain.Repositories;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Authorization;
using Entities = SalesPlatform.Domain.Entities;
using SalesPlatform.Application.OrderItem.Queries;
using SalesPlatform.Application.OrderItem.Commands;
using SalesPlatform.Application.OrderItem.Handlers;

namespace SalesPlatform.Application.Tests.OrderItem
{
    [TestFixture]
    public class OrderItemHandlersTests
    {
        private Mock<ICurrentUser> _currentUser = null!;
        private Mock<IOrderItemRepository> _orderItemRepo = null!;
        private Mock<IOrderRepository> _orderRepo = null!;
        private Mock<IEmployeeRepository> _employeeRepo = null!;

        private CreateOrderItemHandler _createHandler = null!;
        private GetOrderItemsByOrderIdHandler _getByOrderIdHandler = null!;
        private DeleteOrderItemsByOrderIdHandler _deleteHandler = null!;

        [SetUp]
        public void SetUp()
        {
            _currentUser = new Mock<ICurrentUser>();
            _orderItemRepo = new Mock<IOrderItemRepository>();
            _orderRepo = new Mock<IOrderRepository>();
            _employeeRepo = new Mock<IEmployeeRepository>();

            _currentUser.SetupGet(x => x.Role).Returns(EmployeeRole.Admin);
            _currentUser.SetupGet(x => x.EmployeeId).Returns(1);

            _orderItemRepo
                .Setup(x => x.Create(It.IsAny<Entities.OrderItem>()))
                .ReturnsAsync(555L);

            _orderItemRepo
                .Setup(x => x.GetByOrderId(10))
                .ReturnsAsync([]);

            _createHandler = new CreateOrderItemHandler(
                _currentUser.Object,
                _orderItemRepo.Object,
                _orderRepo.Object,
                _employeeRepo.Object);

            _getByOrderIdHandler = new GetOrderItemsByOrderIdHandler(
                _currentUser.Object,
                _orderItemRepo.Object,
                _orderRepo.Object,
                _employeeRepo.Object);

            _deleteHandler = new DeleteOrderItemsByOrderIdHandler(
                _currentUser.Object,
                _orderItemRepo.Object,
                _orderRepo.Object,
                _employeeRepo.Object);
        }

        [Test]
        public async Task CreateOrderItem_ReturnsId_WhenAuthorized()
        {
            var order = new Entities.Order { Id = 10, SalesRepId = 2 };
            _orderRepo.Setup(x => x.GetById(10)).ReturnsAsync(order);

            _employeeRepo
                .Setup(x => x.IsManagedBy(It.IsAny<long>(), It.IsAny<long>()))
                .ReturnsAsync(false);

            var command = new CreateOrderItemCommand(
                OrderId: 10,
                ProductId: 20,
                Quantity: 3,
                UnitPrice: 100m,
                DiscountPercent: 10
            );

            var result = await _createHandler.Handle(command);

            Assert.That(result, Is.EqualTo(555L));
        }

        [Test]
        public void CreateOrderItem_Throws_When_User_Cannot_View_Order()
        {
            _currentUser.SetupGet(x => x.Role).Returns(EmployeeRole.SalesRep);
            _currentUser.SetupGet(x => x.EmployeeId).Returns(99);

            var order = new Entities.Order { Id = 10, SalesRepId = 2 };
            _orderRepo.Setup(x => x.GetById(10)).ReturnsAsync(order);

            _employeeRepo
                .Setup(x => x.IsManagedBy(It.IsAny<long>(), It.IsAny<long>()))
                .ReturnsAsync(false);

            var command = new CreateOrderItemCommand(10, 20, 1, 100m, 0);

            Assert.ThrowsAsync<ForbiddenException>(() =>
                _createHandler.Handle(command));
        }

        [Test]
        public async Task GetOrderItemsByOrderId_ReturnsItems_WhenAuthorized()
        {
            var order = new Entities.Order { Id = 10, SalesRepId = 2 };
            _orderRepo.Setup(x => x.GetById(10)).ReturnsAsync(order);

            var items = new List<Entities.OrderItem>
            {
                new() { Id = 1, OrderId = 10, ProductId = 1, Quantity = 2 },
                new() { Id = 2, OrderId = 10, ProductId = 2, Quantity = 1 }
            };

            _orderItemRepo.Setup(x => x.GetByOrderId(10)).ReturnsAsync(items);

            var result = await _getByOrderIdHandler.Handle(
                new GetOrderItemsByOrderIdQuery(10)
            );

            Assert.Multiple(() =>
            {
                Assert.That(result, Has.Count.EqualTo(2));
                Assert.That(result.All(i => i.OrderId == 10));
            });
        }

        [Test]
        public void GetOrderItemsByOrderId_Throws_When_Unauthorized()
        {
            _currentUser.SetupGet(x => x.Role).Returns(EmployeeRole.SalesRep);
            _currentUser.SetupGet(x => x.EmployeeId).Returns(99);

            var order = new Entities.Order { Id = 10, SalesRepId = 2 };
            _orderRepo.Setup(x => x.GetById(10)).ReturnsAsync(order);

            _employeeRepo
                .Setup(x => x.IsManagedBy(It.IsAny<long>(), It.IsAny<long>()))
                .ReturnsAsync(false);

            Assert.ThrowsAsync<ForbiddenException>(() =>
                _getByOrderIdHandler.Handle(new GetOrderItemsByOrderIdQuery(10)));
        }

        [Test]
        public async Task DeleteOrderItemsByOrderId_Deletes_WhenAuthorized()
        {
            var order = new Entities.Order { Id = 10, SalesRepId = 2 };

            _orderRepo
                .Setup(x => x.GetById(10))
                .ReturnsAsync(order);

            await _deleteHandler.Handle(new DeleteOrderItemsByOrderIdCommand(10));

            _orderItemRepo.Verify(
                x => x.DeleteByOrderId(10), 
                Times.Once
            );
        }

        [Test]
        public void DeleteOrderItemsByOrderId_Throws_When_Unauthorized()
        {
            _currentUser.SetupGet(x => x.Role).Returns(EmployeeRole.SalesRep);
            _currentUser.SetupGet(x => x.EmployeeId).Returns(99);

            var order = new Entities.Order { Id = 10, SalesRepId = 2 };
            _orderRepo.Setup(x => x.GetById(10)).ReturnsAsync(order);

            _employeeRepo
                .Setup(x => x.IsManagedBy(It.IsAny<long>(), It.IsAny<long>()))
                .ReturnsAsync(false);

            Assert.ThrowsAsync<ForbiddenException>(() =>
                _deleteHandler.Handle(new DeleteOrderItemsByOrderIdCommand(10)));
        }

        [Test]
        public void CreateOrderItem_InvalidQuantity_Throws()
        {
            var repo = new Mock<IOrderItemRepository>();
            var user = new Mock<ICurrentUser>();

            var command = new CreateOrderItemCommand(
                OrderId: 1,
                ProductId: 1,
                Quantity: 0,
                UnitPrice: 10m,
                DiscountPercent: 0
            );

            Assert.ThrowsAsync<ArgumentException>(() =>
                _createHandler.Handle(command)
            );

            repo.Verify(x => x.Create(It.IsAny<Entities.OrderItem>()), Times.Never);
        }

        [Test]
        public void CreateOrderItem_InvalidDiscountForQuantity_Throws()
        {
            var repo = new Mock<IOrderItemRepository>();
            var user = new Mock<ICurrentUser>();


            var command = new CreateOrderItemCommand(
                OrderId: 1,
                ProductId: 1,
                Quantity: 1,
                UnitPrice: 100m,
                DiscountPercent: 5
            );

            Assert.ThrowsAsync<ArgumentException>(() =>
                _createHandler.Handle(command)
            );

            repo.Verify(x => x.Create(It.IsAny<Entities.OrderItem>()), Times.Never);
        }
    }
}