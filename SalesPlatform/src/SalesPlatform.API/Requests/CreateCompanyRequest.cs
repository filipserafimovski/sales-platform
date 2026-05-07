using SalesPlatform.Domain.Enums;

namespace SalesPlatform.API.Requests;

public record CreateCompanyRequest(
    string Name,
    CompanyIndustry Industry,
    string? CustomIndustryName = null
);
