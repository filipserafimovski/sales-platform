using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SalesPlatform.Application.Common;
using SalesPlatform.Domain.Constants;
using SalesPlatform.Domain.Discounts;

namespace SalesPlatform.API.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public sealed class BusinessPolicyController(BusinessPolicyOptions options) : ControllerBase
{
    [HttpGet]
    public ActionResult<BusinessPolicyDto> Get()
    {
        var commission = options.CommissionPolicy;
        return Ok(
            new BusinessPolicyDto(
                options
                    .DiscountPolicy.Rules.Select(rule => new DiscountPolicyRuleDto(
                        rule.MinQuantity,
                        rule.MaxQuantity,
                        rule.MaxDiscountPercent,
                        rule.Label,
                        DescribeDiscountRule(rule)
                    ))
                    .ToList(),
                new CommissionPolicyDto([
                    new CommissionPolicyTierDto(
                        "Sales rep",
                        "Base",
                        0,
                        CommissionConstants.MultiplierToPercent(commission.BaseSalesRepMultiplier)
                    ),
                    new CommissionPolicyTierDto(
                        "Sales rep",
                        "Tier 1",
                        commission.Tier1SalesRepThreshold,
                        CommissionConstants.MultiplierToPercent(commission.Tier1SalesRepMultiplier)
                    ),
                    new CommissionPolicyTierDto(
                        "Sales rep",
                        "Tier 2",
                        commission.Tier2SalesRepThreshold,
                        CommissionConstants.MultiplierToPercent(commission.Tier2SalesRepMultiplier)
                    ),
                    new CommissionPolicyTierDto(
                        "Sales manager",
                        "Base",
                        0,
                        CommissionConstants.MultiplierToPercent(
                            commission.BaseSalesManagerMultiplier
                        )
                    ),
                    new CommissionPolicyTierDto(
                        "Sales manager",
                        "Tier 1",
                        commission.Tier1SalesManagerThreshold,
                        CommissionConstants.MultiplierToPercent(
                            commission.Tier1SalesManagerMultiplier
                        )
                    ),
                    new CommissionPolicyTierDto(
                        "Sales manager",
                        "Tier 2",
                        commission.Tier2SalesManagerThreshold,
                        CommissionConstants.MultiplierToPercent(
                            commission.Tier2SalesManagerMultiplier
                        )
                    ),
                ])
            )
        );
    }

    private static string DescribeDiscountRule(DiscountPolicyRule rule)
    {
        return rule.MaxDiscountPercent == 0
            ? "No discount is allowed for this quantity."
            : $"Discount cannot exceed {rule.MaxDiscountPercent}% for this quantity.";
    }
}

public sealed record BusinessPolicyDto(
    IReadOnlyList<DiscountPolicyRuleDto> DiscountRules,
    CommissionPolicyDto Commission
);

public sealed record DiscountPolicyRuleDto(
    int MinQuantity,
    int? MaxQuantity,
    int MaxDiscountPercent,
    string Label,
    string Description
);

public sealed record CommissionPolicyDto(IReadOnlyList<CommissionPolicyTierDto> Tiers);

public sealed record CommissionPolicyTierDto(
    string Role,
    string Tier,
    decimal Threshold,
    decimal RatePercent
);
