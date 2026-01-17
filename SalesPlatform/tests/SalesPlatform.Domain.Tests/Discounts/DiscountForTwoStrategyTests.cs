using SalesPlatform.Domain.Discounts;

namespace SalesPlatform.Domain.Tests.Discounts
{
    [TestFixture]
    public class DiscountForTwoStrategyTests
    {
        private readonly IDiscountStrategy _strategy =
            new DiscountForTwoStrategy();

        [Test]
        public void DiscountUpToTen_Allowed()
        {
            Assert.DoesNotThrow(() =>
                _strategy.EnsureAllowed(10)
            );
        }

        [Test]
        public void DiscountAboveTen_Throws()
        {
            Assert.Throws<ArgumentException>(() =>
                _strategy.EnsureAllowed(11)
            );
        }
    }
}
