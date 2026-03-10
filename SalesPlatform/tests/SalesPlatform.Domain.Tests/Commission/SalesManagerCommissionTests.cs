using SalesPlatform.Domain.Commission.SalesManager;

namespace SalesPlatform.Domain.Tests.Commission
{
    [TestFixture]
    public class SalesManagerCommissionStrategyFactoryTests
    {
        [TestCase(20000, typeof(BaseSalesManagerCommissionStrategy))]
        [TestCase(75000, typeof(Tier1SalesManagerCommissionStrategy))]
        [TestCase(150000, typeof(Tier2SalesManagerCommissionStrategy))]
        public void Resolve_ReturnsCorrectStrategy(decimal cumulativeRevenue, Type expectedType)
        {
            var strategy = SalesManagerCommissionStrategyFactory.Get(cumulativeRevenue);

            Assert.That(strategy, Is.TypeOf(expectedType));
        }
    }

    [TestFixture]
    public class SalesManagerCommissionCalculationTests
    {
        [TestCase(20000, 600)] // 20000 * 3%
        [TestCase(75000, 3750)] // 75000 * 5%
        [TestCase(150000, 10500)] // 150000 * 7%
        public void Calculate_Commission_ReturnsExpected(
            decimal cumulativeRevenue,
            decimal expected
        )
        {
            var strategy = SalesManagerCommissionStrategyFactory.Get(cumulativeRevenue);

            var result = strategy.Calculate(cumulativeRevenue);

            Assert.That(result, Is.EqualTo(expected));
        }
    }
}
