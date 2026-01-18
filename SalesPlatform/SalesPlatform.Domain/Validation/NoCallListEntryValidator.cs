namespace SalesPlatform.Domain.Validation
{
    public static class NoCallListEntryValidator
    {
        public static void Validate(
            long? contactId,
            long? companyId,
            string reason
        )
        {
            if (contactId == null && companyId == null)
            {
                throw new ArgumentException("Either ContactId or CompanyId must be set.");
            }

            if (contactId != null && companyId != null)
            {
                throw new ArgumentException("Inconclusive, NoCallList entry must be either contact or company.");
            }

            if (string.IsNullOrWhiteSpace(reason))
            {
                throw new ArgumentException("Reason for adding to No-Call-List must be provided.");
            }
        }
    }
}