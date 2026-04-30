namespace SalesPlatform.Domain.Discounts
{
    public sealed class DiscountForTwoStrategy(
        int maxDiscountPercent = DiscountPolicyDefaults.TwoItemMaxPercent
    ) : IDiscountStrategy
    {
        public void EnsureAllowed(int discountPercent)
        {
            if (discountPercent > maxDiscountPercent)
            {
                throw new ArgumentException(
                    $"Discount cannot exceed {maxDiscountPercent}% when quantity is 2."
                );
            }
        }
    }
}
