namespace SalesPlatform.Domain.Validation
{
    public static class ContactValidator
    {
        public static void Validate(
            string name,
            string email
        )
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException("Contact name is required.");
            }

            if (!EmailValidator.IsValid(email))
            {
                throw new ArgumentException("Invalid email address.");
            }
        }
    }
}