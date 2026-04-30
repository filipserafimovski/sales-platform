using SalesPlatform.Domain.Constants;

namespace SalesPlatform.Domain.Commission.SalesManager
{
    public sealed class Tier2SalesManagerCommissionStrategy(
        decimal multiplier = CommissionConstants.Tier2SalesManagerMultiplier
    ) : ISalesManagerCommissionStrategy
    {
        public decimal Calculate(decimal cumulativeRevenue) => cumulativeRevenue * multiplier;
    }
}
