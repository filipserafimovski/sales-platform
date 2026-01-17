namespace SalesPlatform.Domain.Validation
{
    public static class OrderItemValidator
    {
        public static void Validate(
            int quantity,
            decimal unitPrice,
            int discountPercent
        )
        {
            if (quantity <= 0)
            {
                throw new ArgumentException("Quantity must be greater than zero.");
            }

            if (unitPrice < 0)
            {
                throw new ArgumentException("Unit price cannot be negative.");
            }

            if (discountPercent < 0 || discountPercent > 100)
            {
                throw new ArgumentException(
                    "Discount percent must be between 0 and 100."
                );
            }
        }
    }
}
