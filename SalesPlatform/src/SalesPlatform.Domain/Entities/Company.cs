using SalesPlatform.Domain.Enums;

namespace SalesPlatform.Domain.Entities
{
    public class Company
    {
        public long Id { get; set; }
        public string Name { get; set; } = null!;
        public CompanyIndustry Industry { get; set; }
        public string? CustomIndustryName { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
