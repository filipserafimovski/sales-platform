using SalesPlatform.Domain.Constants;

namespace SalesPlatform.Domain.Commission.SalesRep
{
    public sealed class Tier2SalesRepCommissionStrategy(
        decimal multiplier = CommissionConstants.Tier2SalesRepMultiplier
    ) : ISalesRepCommissionStrategy
    {
        public decimal Calculate(decimal revenue) => revenue * multiplier;
    }
}
