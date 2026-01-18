namespace SalesPlatform.Domain.Validation
{
    public static class ProductValidator
    {
        public static void Validate(
            string name,
            decimal price
        )
        {
            if (string.IsNullOrEmpty(name))
            {
                throw new ArgumentException("Product must have a name.");
            }

            if (price <= 0)
            {
                throw new ArgumentException("Product price must be greater than 0.");
            }
        }
    }
}