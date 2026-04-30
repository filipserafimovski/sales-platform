using SalesPlatform.Domain.Constants;

namespace SalesPlatform.Domain.Commission.SalesRep
{
    public sealed class Tier1SalesRepCommissionStrategy(
        decimal multiplier = CommissionConstants.Tier1SalesRepMultiplier
    ) : ISalesRepCommissionStrategy
    {
        public decimal Calculate(decimal revenue) => revenue * multiplier;
    }
}
