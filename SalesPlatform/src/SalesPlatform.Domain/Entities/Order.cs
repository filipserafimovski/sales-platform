namespace SalesPlatform.Domain.Entities
{
    public class Order
    {
        public long Id { get; init; }
        public long LeadId { get; init; }
        public long SalesRepId { get; init; }
        public long? OverseenByManagerId { get; init; }
        public decimal TotalAmount { get; init; }
        public bool IsLocked { get; init; }
        public DateTime CreatedAt { get; init; }
    }
}
