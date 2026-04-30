namespace SalesPlatform.Domain.Discounts;

public static class DiscountPolicyDefaults
{
    public const int SingleItemMaxPercent = 0;
    public const int TwoItemMaxPercent = 10;
    public const int ThreePlusItemMaxPercent = 20;
}

public sealed record DiscountPolicy(
    int SingleItemMaxPercent,
    int TwoItemMaxPercent,
    int ThreePlusItemMaxPercent
)
{
    public static readonly DiscountPolicy Default = new(
        DiscountPolicyDefaults.SingleItemMaxPercent,
        DiscountPolicyDefaults.TwoItemMaxPercent,
        DiscountPolicyDefaults.ThreePlusItemMaxPercent
    );

    public IReadOnlyList<DiscountPolicyRule> Rules =>
        [
            new(1, 1, SingleItemMaxPercent, "Single item"),
            new(2, 2, TwoItemMaxPercent, "Two items"),
            new(3, null, ThreePlusItemMaxPercent, "Three or more"),
        ];
}

public sealed record DiscountPolicyRule(
    int MinQuantity,
    int? MaxQuantity,
    int MaxDiscountPercent,
    string Label
);
