namespace SalesPlatform.Domain.Commission.SalesManager
{
    public static class SalesManagerCommissionStrategyFactory
    {
        public static ISalesManagerCommissionStrategy Get(
            decimal cumulativeRevenue,
            CommissionPolicy? policy = null
        )
        {
            policy ??= CommissionPolicy.Default;

            if (cumulativeRevenue >= policy.Tier2SalesManagerThreshold)
            {
                return new Tier2SalesManagerCommissionStrategy(policy.Tier2SalesManagerMultiplier);
            }

            if (cumulativeRevenue >= policy.Tier1SalesManagerThreshold)
            {
                return new Tier1SalesManagerCommissionStrategy(policy.Tier1SalesManagerMultiplier);
            }

            return new BaseSalesManagerCommissionStrategy(policy.BaseSalesManagerMultiplier);
        }
    }
}
