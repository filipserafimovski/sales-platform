namespace SalesPlatform.Domain.Validation
{
    public static class CompanyValidator
    {
        public static void Validate(
            string name
        )
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException("Company name is required.");
            }
        }
    }
}