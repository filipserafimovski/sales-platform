namespace SalesPlatform.Domain.Discounts
{
    public sealed class DiscountForOneStrategy(
        int maxDiscountPercent = DiscountPolicyDefaults.SingleItemMaxPercent
    ) : IDiscountStrategy
    {
        public void EnsureAllowed(int discountPercent)
        {
            if (discountPercent > maxDiscountPercent)
            {
                throw new ArgumentException(
                    maxDiscountPercent == 0
                        ? "Discount is not allowed when quantity is 1."
                        : $"Discount cannot exceed {maxDiscountPercent}% when quantity is 1."
                );
            }
        }
    }
}
