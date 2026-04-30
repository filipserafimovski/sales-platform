using SalesPlatform.Domain.Constants;

namespace SalesPlatform.Domain.Commission.SalesManager
{
    public sealed class BaseSalesManagerCommissionStrategy(
        decimal multiplier = CommissionConstants.BaseSalesManagerMultiplier
    ) : ISalesManagerCommissionStrategy
    {
        public decimal Calculate(decimal cumulativeRevenue) => cumulativeRevenue * multiplier;
    }
}
