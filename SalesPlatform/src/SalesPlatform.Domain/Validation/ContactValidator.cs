namespace SalesPlatform.Domain.Validation
{
    public static class ContactValidator
    {
        public static string? Validate(
            string name,
            string email,
            string? phone = null,
            string? defaultPhoneRegion = null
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

            return PhoneNumberNormalizer.Normalize(phone, defaultPhoneRegion);
        }
    }
}
