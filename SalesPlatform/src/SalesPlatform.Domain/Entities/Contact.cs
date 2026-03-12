namespace SalesPlatform.Domain.Entities
{
    public class Contact
    {
        public long Id { get; set; }
        public long CompanyId { get; set; }
        public string Name { get; set; } = null!;
        public string Email { get; set; } = null!;
        public string? Phone { get; set; }
        public long CreatedBy { get; set; }
        public DateTime? LastContactedOn { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
