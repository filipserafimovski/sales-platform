namespace SalesPlatform.API.Models.Entities
{
    public class Order
    {
        public long Id { get; init; }
        public long CompanyId { get; init; }
        public long SalesRepId { get; init; }
        public decimal TotalAmount { get; init; }
        public DateTime CreatedAt { get; init; }
    }
}
