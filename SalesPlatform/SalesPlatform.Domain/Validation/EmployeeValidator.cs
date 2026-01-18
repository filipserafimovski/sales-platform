namespace SalesPlatform.Domain.Validation
{
    public static class EmployeeValidator
    {
        public static void Validate(
            string name,
            string email
        )
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException("Employee name is required.");
            }

            if (!EmailValidator.IsValid(email))
            {
                throw new ArgumentException("Invalid email address.");
            }
        }
    }
}