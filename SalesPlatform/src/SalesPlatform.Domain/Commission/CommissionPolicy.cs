using SalesPlatform.Domain.Constants;

namespace SalesPlatform.Domain.Commission;

public sealed record CommissionPolicy(
    decimal BaseSalesRepMultiplier,
    decimal Tier1SalesRepMultiplier,
    decimal Tier2SalesRepMultiplier,
    decimal BaseSalesManagerMultiplier,
    decimal Tier1SalesManagerMultiplier,
    decimal Tier2SalesManagerMultiplier,
    decimal Tier1SalesRepThreshold,
    decimal Tier2SalesRepThreshold,
    decimal Tier1SalesManagerThreshold,
    decimal Tier2SalesManagerThreshold
)
{
    public static readonly CommissionPolicy Default = new(
        CommissionConstants.BaseSalesRepMultiplier,
        CommissionConstants.Tier1SalesRepMultiplier,
        CommissionConstants.Tier2SalesRepMultiplier,
        CommissionConstants.BaseSalesManagerMultiplier,
        CommissionConstants.Tier1SalesManagerMultiplier,
        CommissionConstants.Tier2SalesManagerMultiplier,
        CommissionConstants.Tier1SalesRepThreshold,
        CommissionConstants.Tier2SalesRepThreshold,
        CommissionConstants.Tier1SalesManagerThreshold,
        CommissionConstants.Tier2SalesManagerThreshold
    );
}
