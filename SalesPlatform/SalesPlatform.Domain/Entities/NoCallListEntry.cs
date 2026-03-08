namespace SalesPlatform.Domain.Entities
{
    public class NoCallListEntry
    {
        public long Id { get; init; }
        public long? ContactId { get; init; }
        public long? CompanyId { get; init; }
        public string Reason { get; init; } = null!;
        public long CreatedBy { get; init; }
        public DateTime CreatedAt { get; init; }
        public DateTime? ExpiresAt { get; init; }
    }
}
