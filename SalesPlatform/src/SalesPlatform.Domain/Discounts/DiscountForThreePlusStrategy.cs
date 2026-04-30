namespace SalesPlatform.Domain.Discounts
{
    public sealed class DiscountForThreePlusStrategy(
        int maxDiscountPercent = DiscountPolicyDefaults.ThreePlusItemMaxPercent
    ) : IDiscountStrategy
    {
        public void EnsureAllowed(int discountPercent)
        {
            if (discountPercent > maxDiscountPercent)
            {
                throw new ArgumentException(
                    $"Discount cannot exceed {maxDiscountPercent}% when quantity is 3 or more."
                );
            }
        }
    }
}
