namespace SalesPlatform.Domain.Commission.SalesRep
{
    public static class SalesRepCommissionStrategyFactory
    {
        public static ISalesRepCommissionStrategy Get(decimal revenue)
        {
            if (revenue >= CommissionConstants.Tier2SalesRepThreshold)
            {
                return new Tier2SalesRepCommissionStrategy();
            }

            if (revenue >= CommissionConstants.Tier1SalesRepThreshold)
            {
                return new Tier1SalesRepCommissionStrategy();
            }

            return new BaseSalesRepCommissionStrategy();
        }
    }
}