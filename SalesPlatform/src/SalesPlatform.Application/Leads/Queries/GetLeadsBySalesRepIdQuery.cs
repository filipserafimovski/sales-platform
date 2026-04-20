using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Common.Pagination;
using SalesPlatform.Application.Leads.DTOs;

namespace SalesPlatform.Application.Leads.Queries
{
    public record GetLeadsBySalesRepIdQuery(long SalesRepId, int Page, int PageSize)
        : IQuery<PagedResult<LeadDto>>;
}
