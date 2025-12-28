namespace SalesPlatform.API.Models.Entities
{
    public class FollowUp
    {
        public long Id { get; init; }
        public long LeadId { get; init; }
        public DateTime ContactedOn { get; init; }
        public string? Notes { get; init; }
        public long CreatedBy { get; init; }
        public DateTime CreatedAt { get; init; }
    }
}
