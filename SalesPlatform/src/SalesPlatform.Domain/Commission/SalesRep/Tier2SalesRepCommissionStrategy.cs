using SalesPlatform.Domain.Constants;

namespace SalesPlatform.Domain.Commission.SalesRep
{
    public sealed class Tier2SalesRepCommissionStrategy : ISalesRepCommissionStrategy
    {
        public decimal Calculate(decimal revenue) =>
            revenue * CommissionConstants.Tier2SalesRepMultiplier;
    }
}
