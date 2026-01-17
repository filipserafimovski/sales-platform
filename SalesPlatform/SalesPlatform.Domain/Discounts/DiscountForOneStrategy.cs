namespace SalesPlatform.Domain.Discounts
{
    public sealed class DiscountForOneStrategy : IDiscountStrategy
    {
        public void EnsureAllowed(int discountPercent)
        {
            if (discountPercent != 0)
            {
                throw new ArgumentException(
                    "Discount is not allowed when quantity is 1."
                );
            }
        }
    }
}
