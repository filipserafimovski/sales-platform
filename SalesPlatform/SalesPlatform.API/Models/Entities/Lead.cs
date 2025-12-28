using SalesPlatform.API.Models.Enums;

namespace SalesPlatform.API.Models.Entities
{
    public class Lead
    {
        public long Id { get; init; }
        public long ContactId { get; init; }
        public long SalesRepId { get; init; }
        public LeadStatus Status { get; init; }
        public DateTime CreatedAt { get; init; }
    }
}
