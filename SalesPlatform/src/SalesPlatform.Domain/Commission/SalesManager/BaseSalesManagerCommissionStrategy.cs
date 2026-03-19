using SalesPlatform.Domain.Constants;

namespace SalesPlatform.Domain.Commission.SalesManager
{
    public sealed class BaseSalesManagerCommissionStrategy : ISalesManagerCommissionStrategy
    {
        public decimal Calculate(decimal cumulativeRevenue) =>
            cumulativeRevenue * CommissionConstants.BaseSalesManagerMultiplier;
    }
}
