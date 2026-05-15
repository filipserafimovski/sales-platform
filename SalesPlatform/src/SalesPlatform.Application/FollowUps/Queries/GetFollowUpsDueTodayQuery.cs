using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Common.Pagination;
using SalesPlatform.Application.FollowUps.DTOs;

namespace SalesPlatform.Application.FollowUps.Queries;

public record GetFollowUpsDueTodayQuery(
    DateTime Timestamp,
    int Page,
    int PageSize,
    long EmployeeId,
    string? TimeZone = null
) : IQuery<PagedResult<FollowUpDto>>;
