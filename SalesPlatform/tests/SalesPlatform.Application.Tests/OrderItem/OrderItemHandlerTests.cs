using Moq;
using SalesPlatform.Domain.Repositories;
using Entities = SalesPlatform.Domain.Entities;
using SalesPlatform.Application.OrderItem.Queries;
using SalesPlatform.Application.OrderItem.Commands;
using SalesPlatform.Application.OrderItem.Handlers;

namespace SalesPlatform.Application.Tests.OrderItem
{
    [TestFixture]
    public class OrderItemHandlersTests
    {
        private Mock<IOrderItemRepository> _repo = null!;
        private CreateOrderItemHandler _createHandler = null!;
        private GetOrderItemsByOrderIdHandler _getByOrderIdHandler = null!;
        private DeleteOrderItemsByOrderIdHandler _deleteHandler = null!;

        [SetUp]
        public void SetUp()
        {
            _repo = new Mock<IOrderItemRepository>();

            _repo.Setup(x => x.Create(It.IsAny<Entities.OrderItem>()))
                 .ReturnsAsync(555L);

            _createHandler = new CreateOrderItemHandler(_repo.Object);
            _getByOrderIdHandler = new GetOrderItemsByOrderIdHandler(_repo.Object);
            _deleteHandler = new DeleteOrderItemsByOrderIdHandler(_repo.Object);
        }

        [Test]
        public async Task CreateOrderItem_ReturnsId()
        {
            var command = new CreateOrderItemCommand(
                OrderId: 10,
                ProductId: 20,
                Quantity: 3,
                UnitPrice: 100m,
                DiscountPercent: 10
            );

            var result = await _createHandler.Handle(command);

            _repo.Verify(x => x.Create(It.Is<Entities.OrderItem>(i =>
                i.OrderId == 10 &&
                i.ProductId == 20 &&
                i.Quantity == 3 &&
                i.UnitPrice == 100m &&
                i.DiscountPercent == 10 &&
                i.CreatedAt != default
            )), Times.Once);

            Assert.That(result, Is.EqualTo(555L));
        }

        [Test]
        public async Task GetOrderItemsByOrderId_ReturnsItems()
        {
            var items = new List<Entities.OrderItem>
            {
                new() { Id = 1, OrderId = 10, ProductId = 1, Quantity = 2 },
                new() { Id = 2, OrderId = 10, ProductId = 2, Quantity = 1 }
            };

            _repo.Setup(x => x.GetByOrderId(10)).ReturnsAsync(items);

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
        public async Task DeleteOrderItemsByOrderId_CallsRepository()
        {
            var command = new DeleteOrderItemsByOrderIdCommand(10);

            await _deleteHandler.Handle(command);

            _repo.Verify(x => x.DeleteByOrderId(10), Times.Once);
        }
    }
}