namespace SalesPlatform.Domain.Discounts
{
    public static class DiscountStrategyFactory
    {
        public static IDiscountStrategy Get(int quantity, DiscountPolicy? policy = null)
        {
            policy ??= DiscountPolicy.Default;

            return quantity switch
            {
                1 => new DiscountForOneStrategy(policy.SingleItemMaxPercent),
                2 => new DiscountForTwoStrategy(policy.TwoItemMaxPercent),
                >= 3 => new DiscountForThreePlusStrategy(policy.ThreePlusItemMaxPercent),
                _ => throw new InvalidOperationException("Invalid quantity."),
            };
        }
    }
}
