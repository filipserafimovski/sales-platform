using SalesPlatform.Domain.Constants;

namespace SalesPlatform.Domain.Commission.SalesRep
{
    public sealed class BaseSalesRepCommissionStrategy(
        decimal multiplier = CommissionConstants.BaseSalesRepMultiplier
    ) : ISalesRepCommissionStrategy
    {
        public decimal Calculate(decimal revenue) => revenue * multiplier;
    }
}
