using SalesPlatform.Application.Companies.DTOs;
using SalesPlatform.Domain.Entities;

namespace SalesPlatform.Application.Companies;

public static class CompanyMapper
{
    public static CompanyDto ToDto(this Company company)
    {
        return new CompanyDto(
            company.Id,
            company.Name,
            company.Industry.ToString(),
            company.CreatedAt
        );
    }
}
