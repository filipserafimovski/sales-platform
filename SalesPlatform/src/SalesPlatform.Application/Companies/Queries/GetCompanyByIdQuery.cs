using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Companies.DTOs;

namespace SalesPlatform.Application.Companies.Queries
{
    public record GetCompanyByIdQuery(long Id) : IQuery<CompanyDto>;
}
