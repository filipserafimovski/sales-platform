using SalesPlatform.Domain.Commission;
using SalesPlatform.Domain.Constants;
using SalesPlatform.Domain.Discounts;
using SalesPlatform.Domain.Validation;

namespace SalesPlatform.Application.Common;

public sealed record BusinessPolicyOptions(
    DiscountPolicy DiscountPolicy,
    CommissionPolicy CommissionPolicy
)
{
    public static BusinessPolicyOptions FromEnvironment()
    {
        return new BusinessPolicyOptions(ReadDiscountPolicy(), ReadCommissionPolicy());
    }

    private static DiscountPolicy ReadDiscountPolicy()
    {
        return new DiscountPolicy(
            ReadDiscountPercent(
                "SALESPLATFORM_DISCOUNT_SINGLE_ITEM_MAX_PERCENT",
                DiscountPolicy.Default.SingleItemMaxPercent
            ),
            ReadDiscountPercent(
                "SALESPLATFORM_DISCOUNT_TWO_ITEM_MAX_PERCENT",
                DiscountPolicy.Default.TwoItemMaxPercent
            ),
            ReadDiscountPercent(
                "SALESPLATFORM_DISCOUNT_THREE_PLUS_ITEM_MAX_PERCENT",
                DiscountPolicy.Default.ThreePlusItemMaxPercent
            )
        );
    }

    private static CommissionPolicy ReadCommissionPolicy()
    {
        return new CommissionPolicy(
            ReadMultiplier(
                "SALESPLATFORM_COMMISSION_SALES_REP_BASE_PERCENT",
                CommissionConstants.MultiplierToPercent(CommissionConstants.BaseSalesRepMultiplier)
            ),
            ReadMultiplier(
                "SALESPLATFORM_COMMISSION_SALES_REP_TIER1_PERCENT",
                CommissionConstants.MultiplierToPercent(CommissionConstants.Tier1SalesRepMultiplier)
            ),
            ReadMultiplier(
                "SALESPLATFORM_COMMISSION_SALES_REP_TIER2_PERCENT",
                CommissionConstants.MultiplierToPercent(CommissionConstants.Tier2SalesRepMultiplier)
            ),
            ReadMultiplier(
                "SALESPLATFORM_COMMISSION_SALES_MANAGER_BASE_PERCENT",
                CommissionConstants.MultiplierToPercent(
                    CommissionConstants.BaseSalesManagerMultiplier
                )
            ),
            ReadMultiplier(
                "SALESPLATFORM_COMMISSION_SALES_MANAGER_TIER1_PERCENT",
                CommissionConstants.MultiplierToPercent(
                    CommissionConstants.Tier1SalesManagerMultiplier
                )
            ),
            ReadMultiplier(
                "SALESPLATFORM_COMMISSION_SALES_MANAGER_TIER2_PERCENT",
                CommissionConstants.MultiplierToPercent(
                    CommissionConstants.Tier2SalesManagerMultiplier
                )
            ),
            EnvironmentSettings.GetDecimal(
                "SALESPLATFORM_COMMISSION_SALES_REP_TIER1_THRESHOLD",
                CommissionConstants.Tier1SalesRepThreshold
            ),
            EnvironmentSettings.GetDecimal(
                "SALESPLATFORM_COMMISSION_SALES_REP_TIER2_THRESHOLD",
                CommissionConstants.Tier2SalesRepThreshold
            ),
            EnvironmentSettings.GetDecimal(
                "SALESPLATFORM_COMMISSION_SALES_MANAGER_TIER1_THRESHOLD",
                CommissionConstants.Tier1SalesManagerThreshold
            ),
            EnvironmentSettings.GetDecimal(
                "SALESPLATFORM_COMMISSION_SALES_MANAGER_TIER2_THRESHOLD",
                CommissionConstants.Tier2SalesManagerThreshold
            )
        );
    }

    private static int ReadDiscountPercent(string name, int defaultValue)
    {
        var value = EnvironmentSettings.GetInt(name, defaultValue, minValue: 0);
        return Math.Min(value, OrderItemValidator.MaxDiscountPercent);
    }

    private static decimal ReadMultiplier(string name, decimal defaultPercent)
    {
        return EnvironmentSettings.GetDecimal(name, defaultPercent) / 100m;
    }
}
