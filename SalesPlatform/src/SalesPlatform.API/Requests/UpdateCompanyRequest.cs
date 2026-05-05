using SalesPlatform.Domain.Enums;

namespace SalesPlatform.API.Requests;

public record UpdateCompanyRequest(
    string Name,
    CompanyIndustry Industry,
    string? CustomIndustryName = null
);
