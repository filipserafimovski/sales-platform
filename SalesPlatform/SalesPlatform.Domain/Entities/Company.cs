using SalesPlatform.Domain.Enums;

namespace SalesPlatform.Domain.Entities
{
    public class Company
    {
        public long Id { get; init; }
        public string Name { get; init; } = null!;
        public CompanyIndustry Industry { get; init; }
        public DateTime CreatedAt { get; init; }
    }
}
