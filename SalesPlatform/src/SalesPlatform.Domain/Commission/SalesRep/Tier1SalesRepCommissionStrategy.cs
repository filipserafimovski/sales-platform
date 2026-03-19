using SalesPlatform.Domain.Constants;

namespace SalesPlatform.Domain.Commission.SalesRep
{
    public sealed class Tier1SalesRepCommissionStrategy : ISalesRepCommissionStrategy
    {
        public decimal Calculate(decimal revenue) =>
            revenue * CommissionConstants.Tier1SalesRepMultiplier;
    }
}
