using SalesPlatform.Domain.Constants;

namespace SalesPlatform.Domain.Commission.SalesManager
{
    public sealed class Tier1SalesManagerCommissionStrategy(
        decimal multiplier = CommissionConstants.Tier1SalesManagerMultiplier
    ) : ISalesManagerCommissionStrategy
    {
        public decimal Calculate(decimal cumulativeRevenue) => cumulativeRevenue * multiplier;
    }
}
