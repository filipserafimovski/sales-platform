using SalesPlatform.Domain.Constants;

namespace SalesPlatform.Domain.Commission.SalesManager
{
    public sealed class Tier2SalesManagerCommissionStrategy : ISalesManagerCommissionStrategy
    {
        public decimal Calculate(decimal cumulativeRevenue) =>
            cumulativeRevenue * CommissionConstants.Tier2SalesManagerMultiplier;
    }
}
