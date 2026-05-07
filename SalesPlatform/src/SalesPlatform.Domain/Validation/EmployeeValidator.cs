namespace SalesPlatform.Domain.Validation
{
    public static class EmployeeValidator
    {
        public static void Validate(string name, string email, string? password = null)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException("Employee name is required.");
            }

            if (!EmailValidator.IsValid(email))
            {
                throw new ArgumentException("Invalid email address.");
            }

            if (password is not null && string.IsNullOrWhiteSpace(password))
            {
                throw new ArgumentException("Employee password is required.");
            }

            if (password is not null && password.Length < 8)
            {
                throw new ArgumentException("Employee password must be at least 8 characters.");
            }
        }
    }
}
