using SalesPlatform.Domain.Commission.SalesRep;

namespace SalesPlatform.Domain.Tests.Commission
{
    [TestFixture]
    public class SalesRepCommissionStrategyFactoryTests
    {
        [TestCase(5000, typeof(BaseSalesRepCommissionStrategy))]
        [TestCase(15000, typeof(Tier1SalesRepCommissionStrategy))]
        [TestCase(25000, typeof(Tier2SalesRepCommissionStrategy))]
        public void Get_ReturnsCorrectStrategy(decimal revenue, Type expectedType)
        {
            var strategy = SalesRepCommissionStrategyFactory.Get(revenue);

            Assert.That(strategy, Is.TypeOf(expectedType));
        }
    }

    [TestFixture]
    public class SalesRepCommissionCalculationTests
    {
        [TestCase(5000, 250)]       // 5000 * 5%
        [TestCase(15000, 1125)]     // 15000 * 7.5%
        [TestCase(25000, 2500)]     // 25000 * 10%
        public void Calculate_Commission_ReturnsExpected(decimal revenue, decimal expected)
        {
            var strategy = SalesRepCommissionStrategyFactory.Get(revenue);

            var result = strategy.Calculate(revenue);

            Assert.That(result, Is.EqualTo(expected));
        }
    }
}