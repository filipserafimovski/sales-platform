using SalesPlatform.Domain.Enums;

namespace SalesPlatform.API.Requests;

public record CreateContactRequest(
    string CompanyName,
    CompanyIndustry CompanyIndustry,
    string Name,
    string Email,
    string? Phone,
    string? CompanyCustomIndustryName = null
);
