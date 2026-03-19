using SalesPlatform.Domain.Constants;

namespace SalesPlatform.Domain.Commission.SalesManager
{
    public sealed class Tier1SalesManagerCommissionStrategy : ISalesManagerCommissionStrategy
    {
        public decimal Calculate(decimal cumulativeRevenue) =>
            cumulativeRevenue * CommissionConstants.Tier1SalesManagerMultiplier;
    }
}
