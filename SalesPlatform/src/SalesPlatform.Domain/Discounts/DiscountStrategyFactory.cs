namespace SalesPlatform.Domain.Discounts
{
    public static class DiscountStrategyFactory
    {
        public static IDiscountStrategy Get(int quantity)
        {
            return quantity switch
            {
                1 => new DiscountForOneStrategy(),
                2 => new DiscountForTwoStrategy(),
                >= 3 => new DiscountForThreePlusStrategy(),
                _ => throw new InvalidOperationException("Invalid quantity."),
            };
        }
    }
}
