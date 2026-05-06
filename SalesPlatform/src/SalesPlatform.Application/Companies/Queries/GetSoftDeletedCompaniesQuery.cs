using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Common.Pagination;
using SalesPlatform.Application.Companies.DTOs;

namespace SalesPlatform.Application.Companies.Queries
{
    public record GetSoftDeletedCompaniesQuery(int Page, int PageSize, string? Search = null)
        : IQuery<PagedResult<CompanyDto>>;
}
