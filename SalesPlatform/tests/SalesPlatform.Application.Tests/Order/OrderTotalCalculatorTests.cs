using Moq;
using SalesPlatform.Domain.Repositories;
using SalesPlatform.Application.Order.Helpers;
using Entities = SalesPlatform.Domain.Entities;

namespace SalesPlatform.Application.Tests.Order
{
    [TestFixture]
    public class OrderTotalCalculatorTests
    {
        private Mock<IOrderRepository> _orderRepo = null!;
        private Mock<IOrderItemRepository> _orderItemRepo = null!;

        [SetUp]
        public void SetUp()
        {
            _orderRepo = new Mock<IOrderRepository>();
            _orderItemRepo = new Mock<IOrderItemRepository>();
        }

        [Test]
        public void ComputeTotal_CalculatesCorrectly()
        {
            var items = new List<Entities.OrderItem>
            {
                new() { Quantity = 1, UnitPrice = 100m, DiscountPercent = 0 },
                new() { Quantity = 2, UnitPrice = 50m, DiscountPercent = 10 },
                new() { Quantity = 3, UnitPrice = 30m, DiscountPercent = 20 }
            };

            var total = OrderTotalCalculator.ComputeTotal(items);

            // manual calculation:
            // 100*1*(1-0) = 100
            // 50*2*(1-0.1) = 90
            // 30*3*(1-0.2) = 72
            // total = 100 + 90 + 72 = 262
            Assert.That(total, Is.EqualTo(262m));
        }

        [Test]
        public async Task Calculate_UpdatesRepoWithCorrectTotal()
        {
            var orderId = 101L;
            var items = new List<Entities.OrderItem>
            {
                new() { Quantity = 2, UnitPrice = 50m, DiscountPercent = 10 },
                new() { Quantity = 1, UnitPrice = 100m, DiscountPercent = 0 }
            };

            _orderItemRepo
                .Setup(x => x.GetByOrderId(orderId))
                .ReturnsAsync(items);

            decimal capturedTotal = 0;
            _orderRepo
                .Setup(x => x.UpdateTotalAmount(orderId, It.IsAny<decimal>()))
                .Callback<long, decimal>((_, total) => capturedTotal = total)
                .Returns(Task.CompletedTask);

            await OrderTotalCalculator.Calculate(
                orderId, 
                _orderRepo.Object, 
                _orderItemRepo.Object
            );

            // calculation: 50*2*0.9 = 90, 100*1 = 100 => total 190
            Assert.That(capturedTotal, Is.EqualTo(190m));

            _orderItemRepo.Verify(
                x => x.GetByOrderId(orderId), 
                Times.Once
            );

            _orderRepo.Verify(
                x => x.UpdateTotalAmount(orderId, 190m), 
                Times.Once
            );
        }

        [Test]
        public async Task Calculate_NoItems_SetsZeroTotal()
        {
            var orderId = 102L;
            _orderItemRepo
                .Setup(x => x.GetByOrderId(orderId))
                .ReturnsAsync([]);

            decimal capturedTotal = 999m;
            _orderRepo
                .Setup(x => x.UpdateTotalAmount(orderId, It.IsAny<decimal>()))
                .Callback<long, decimal>((_, total) => capturedTotal = total)
                .Returns(Task.CompletedTask);

            await OrderTotalCalculator.Calculate(
                orderId, 
                _orderRepo.Object, 
                _orderItemRepo.Object
            );

            Assert.That(capturedTotal, Is.EqualTo(0m));

            _orderItemRepo.Verify(
                x => x.GetByOrderId(orderId), 
                Times.Once
            );

            _orderRepo.Verify(
                x => x.UpdateTotalAmount(orderId, 0m), 
                Times.Once
            );
        }
    }
}
