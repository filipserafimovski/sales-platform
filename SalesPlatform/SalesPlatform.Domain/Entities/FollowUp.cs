namespace SalesPlatform.Domain.Entities
{
    public class FollowUp
    {
        public long Id { get; init; }

        public long LeadId { get; init; }

        public long AssignedTo { get; init; }

        public DateTime DueAt { get; set; }

        public string? Notes { get; set; }

        public DateTime? CompletedAt { get; set; }

        public DateTime CreatedAt { get; init; }
    }
}
