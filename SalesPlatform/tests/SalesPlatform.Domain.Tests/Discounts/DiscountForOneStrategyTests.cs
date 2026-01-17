using SalesPlatform.Domain.Discounts;

namespace SalesPlatform.Domain.Tests.Discounts
{
    [TestFixture]
    public class DiscountForOneStrategyTests
    {
        private readonly IDiscountStrategy _strategy =
            new DiscountForOneStrategy();

        [Test]
        public void DiscountZero_Allowed()
        {
            Assert.DoesNotThrow(() =>
                _strategy.EnsureAllowed(0)
            );
        }

        [Test]
        public void DiscountNonZero_Throws()
        {
            Assert.Throws<ArgumentException>(() =>
                _strategy.EnsureAllowed(5)
            );
        }
    }
}
