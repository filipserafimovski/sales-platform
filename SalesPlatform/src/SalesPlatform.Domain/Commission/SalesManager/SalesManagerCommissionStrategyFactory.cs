using SalesPlatform.Domain.Constants;

namespace SalesPlatform.Domain.Commission.SalesManager
{
    public static class SalesManagerCommissionStrategyFactory
    {
        public static ISalesManagerCommissionStrategy Get(decimal cumulativeRevenue)
        {
            return cumulativeRevenue switch
            {
                >= CommissionConstants.Tier2SalesManagerThreshold =>
                    new Tier2SalesManagerCommissionStrategy(),
                >= CommissionConstants.Tier1SalesManagerThreshold =>
                    new Tier1SalesManagerCommissionStrategy(),
                _ => new BaseSalesManagerCommissionStrategy(),
            };
        }
    }
}
