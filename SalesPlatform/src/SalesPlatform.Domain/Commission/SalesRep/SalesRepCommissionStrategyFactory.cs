namespace SalesPlatform.Domain.Commission.SalesRep
{
    public static class SalesRepCommissionStrategyFactory
    {
        public static ISalesRepCommissionStrategy Get(
            decimal revenue,
            CommissionPolicy? policy = null
        )
        {
            policy ??= CommissionPolicy.Default;

            if (revenue >= policy.Tier2SalesRepThreshold)
            {
                return new Tier2SalesRepCommissionStrategy(policy.Tier2SalesRepMultiplier);
            }

            if (revenue >= policy.Tier1SalesRepThreshold)
            {
                return new Tier1SalesRepCommissionStrategy(policy.Tier1SalesRepMultiplier);
            }

            return new BaseSalesRepCommissionStrategy(policy.BaseSalesRepMultiplier);
        }
    }
}
