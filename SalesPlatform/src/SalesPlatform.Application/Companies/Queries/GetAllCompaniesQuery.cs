using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Companies.DTOs;

namespace SalesPlatform.Application.Companies.Queries
{
    public record GetAllCompaniesQuery() : IQuery<IReadOnlyList<CompanyDto>>;
}
