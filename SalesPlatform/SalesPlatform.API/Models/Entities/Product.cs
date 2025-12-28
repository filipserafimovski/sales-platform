namespace SalesPlatform.API.Models.Entities
{
    public class Product
    {
        public long Id { get; init; }
        public string Name { get; init; } = null!;
        public string? Description { get; init; }
        public decimal Price { get; init; }
        public DateTime CreatedAt { get; init; }
    }
}
