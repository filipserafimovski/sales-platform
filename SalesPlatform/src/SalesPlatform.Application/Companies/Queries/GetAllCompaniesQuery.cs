using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Common.Pagination;
using SalesPlatform.Application.Companies.DTOs;

namespace SalesPlatform.Application.Companies.Queries
{
    public record GetAllCompaniesQuery(int Page, int PageSize) : IQuery<PagedResult<CompanyDto>>;
}
