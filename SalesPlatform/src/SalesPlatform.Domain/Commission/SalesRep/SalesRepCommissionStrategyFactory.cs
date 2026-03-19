using SalesPlatform.Domain.Constants;

namespace SalesPlatform.Domain.Commission.SalesRep
{
    public static class SalesRepCommissionStrategyFactory
    {
        public static ISalesRepCommissionStrategy Get(decimal revenue)
        {
            return revenue switch
            {
                >= CommissionConstants.Tier2SalesRepThreshold =>
                    new Tier2SalesRepCommissionStrategy(),
                >= CommissionConstants.Tier1SalesRepThreshold =>
                    new Tier1SalesRepCommissionStrategy(),
                _ => new BaseSalesRepCommissionStrategy(),
            };
        }
    }
}
