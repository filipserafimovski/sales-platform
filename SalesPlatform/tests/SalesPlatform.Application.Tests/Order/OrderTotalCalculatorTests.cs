using Moq;
using SalesPlatform.Application.Order.Helpers;
using SalesPlatform.Domain.Repositories;
using Entities = SalesPlatform.Domain.Entities;

namespace SalesPlatform.Application.Tests.Order
{
    [TestFixture]
    public class OrderTotalCalculatorTests
    {
        [Test]
        public void ComputeTotal_CalculatesCorrectly()
        {
            var items = new List<Entities.OrderItem>
            {
                new()
                {
                    Quantity = 1,
                    UnitPrice = 100m,
                    DiscountPercent = 0,
                },
                new()
                {
                    Quantity = 2,
                    UnitPrice = 50m,
                    DiscountPercent = 10,
                },
                new()
                {
                    Quantity = 3,
                    UnitPrice = 30m,
                    DiscountPercent = 20,
                },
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
        public void ComputeTotal_WithNoItems_ReturnsZero()
        {
            var total = OrderTotalCalculator.ComputeTotal([]);
            Assert.That(total, Is.EqualTo(0m));
        }
    }
}
