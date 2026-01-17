namespace SalesPlatform.Domain.Discounts
{
    public sealed class DiscountForTwoStrategy : IDiscountStrategy
    {
        public void EnsureAllowed(int discountPercent)
        {
            if (discountPercent > 10)
            {
                throw new ArgumentException(
                    "Discount cannot exceed 10% when quantity is 2."
                );
            }
        }
    }
}
