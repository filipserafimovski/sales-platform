namespace SalesPlatform.Domain.Commission.SalesManager
{
    public static class SalesManagerCommissionStrategyFactory
    {
        public static ISalesManagerCommissionStrategy Get(decimal cumulativeRevenue)
        {
            if (cumulativeRevenue >= CommissionConstants.Tier2SalesManagerThreshold)
            {
                return new Tier2SalesManagerCommissionStrategy();
            }

            if (cumulativeRevenue >= CommissionConstants.Tier1SalesManagerThreshold)
            {
                return new Tier1SalesManagerCommissionStrategy();
            }

            return new BaseSalesManagerCommissionStrategy();
        }
    }
}