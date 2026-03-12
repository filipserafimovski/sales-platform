namespace SalesPlatform.Domain.Discounts
{
    public interface IDiscountStrategy
    {
        void EnsureAllowed(int discountPercent);
    }
}
