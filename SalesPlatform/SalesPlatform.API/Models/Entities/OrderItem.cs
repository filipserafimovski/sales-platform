namespace SalesPlatform.API.Models.Entities
{
    public class OrderItem
    {
        public long Id { get; init; }
        public long OrderId { get; init; }
        public long ProductId { get; init; }
        public int Quantity { get; init; }
        public decimal UnitPrice { get; init; }
        public int DiscountPercent { get; init; }
        public DateTime CreatedAt { get; init; }
    }
}
