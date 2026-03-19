using SalesPlatform.Domain.Constants;

namespace SalesPlatform.Domain.Commission.SalesRep
{
    public sealed class BaseSalesRepCommissionStrategy : ISalesRepCommissionStrategy
    {
        public decimal Calculate(decimal revenue) =>
            revenue * CommissionConstants.BaseSalesRepMultiplier;
    }
}
