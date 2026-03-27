using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Companies.DTOs;

namespace SalesPlatform.Application.Companies.Queries
{
    public record GetCompanyByIdQuery(long Id) : IQuery<CompanyDto>;
}
