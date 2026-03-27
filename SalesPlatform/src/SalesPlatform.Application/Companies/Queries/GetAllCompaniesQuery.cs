using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Companies.DTOs;

namespace SalesPlatform.Application.Companies.Queries
{
    public record GetAllCompaniesQuery() : IQuery<IReadOnlyList<CompanyDto>>;
}
