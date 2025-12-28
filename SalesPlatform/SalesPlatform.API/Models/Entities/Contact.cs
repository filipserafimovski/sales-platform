namespace SalesPlatform.API.Models.Entities
{
    public class Contact
    {
        public long Id { get; init; }
        public long CompanyId { get; init; }
        public string Name { get; init; } = null!;
        public string Email { get; init; } = null!;
        public string? Phone { get; init; }
        public long CreatedBy { get; init; }
        public DateTime? LastContactedOn { get; init; }
        public DateTime CreatedAt { get; init; }
    }
}
