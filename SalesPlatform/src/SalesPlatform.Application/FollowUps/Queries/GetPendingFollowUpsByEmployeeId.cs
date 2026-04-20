using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Common.Pagination;
using SalesPlatform.Application.FollowUps.DTOs;

namespace SalesPlatform.Application.FollowUps.Queries
{
    public record GetPendingFollowUpsByEmployeeQuery(long EmployeeId, int Page, int PageSize)
        : IQuery<PagedResult<FollowUpDto>>;
}
