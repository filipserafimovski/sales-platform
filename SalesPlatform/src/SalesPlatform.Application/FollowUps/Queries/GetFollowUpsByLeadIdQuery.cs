using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Common.Pagination;
using SalesPlatform.Application.FollowUps.DTOs;

namespace SalesPlatform.Application.FollowUps.Queries
{
    public record GetFollowUpsByLeadIdQuery(long LeadId, int Page, int PageSize)
        : IQuery<PagedResult<FollowUpDto>>;
}
