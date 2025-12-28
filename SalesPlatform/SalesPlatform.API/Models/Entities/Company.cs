using SalesPlatform.API.Models.Enums;

namespace SalesPlatform.API.Models.Entities
{
    public class Company
    {
        public long Id { get; init; }
        public string Name { get; init; } = null!;
        public CompanyIndustry Industry { get; init; }
        public DateTime CreatedAt { get; init; }
    }
}
