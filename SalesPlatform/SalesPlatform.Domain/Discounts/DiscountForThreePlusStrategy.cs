namespace SalesPlatform.Domain.Discounts
{
    public sealed class DiscountForThreePlusStrategy : IDiscountStrategy
    {
        public void EnsureAllowed(int discountPercent)
        {
            if (discountPercent > 20)
            {
                throw new ArgumentException(
                    "Discount cannot exceed 20% when quantity is 3 or more."
                );
            }
        }
    }
}
