using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Common.Pagination;
using SalesPlatform.Application.Leads.DTOs;

namespace SalesPlatform.Application.Leads.Queries
{
    public record GetSoftDeletedLeadsQuery(int Page, int PageSize, string? Search = null)
        : IQuery<PagedResult<LeadDto>>;
}
