using SalesPlatform.Application.Companies.DTOs;
using SalesPlatform.Domain.Entities;

namespace SalesPlatform.Application.Companies;

public static class CompanyMapper
{
    public static CompanyDto ToDto(this Company company)
    {
        var industry =
            company.Industry == Domain.Enums.CompanyIndustry.Other
            && !string.IsNullOrWhiteSpace(company.CustomIndustryName)
                ? company.CustomIndustryName
                : company.Industry.ToString();

        return new CompanyDto(
            company.Id,
            company.Name,
            industry,
            company.CustomIndustryName,
            company.CreatedAt
        );
    }
}
