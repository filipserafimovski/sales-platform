using SalesPlatform.Domain.Discounts;

namespace SalesPlatform.Domain.Tests.Discounts
{
    [TestFixture]
    public class DiscountForThreePlusStrategyTests
    {
        private readonly IDiscountStrategy _strategy =
            new DiscountForThreePlusStrategy();

        [Test]
        public void DiscountUpToTwenty_Allowed()
        {
            Assert.DoesNotThrow(() =>
                _strategy.EnsureAllowed(20)
            );
        }

        [Test]
        public void DiscountAboveTwenty_Throws()
        {
            Assert.Throws<ArgumentException>(() =>
                _strategy.EnsureAllowed(21)
            );
        }
    }
}
