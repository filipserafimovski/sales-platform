using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions.Auth;
using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.Common;
using SalesPlatform.Application.Common.Pagination;
using SalesPlatform.Application.FollowUps.DTOs;
using SalesPlatform.Application.FollowUps.Queries;

namespace SalesPlatform.Application.FollowUps.Handlers
{
    public class GetFollowUpsDueTodayHandler(
        ILogger<GetFollowUpsDueTodayHandler> logger,
        ICurrentUser currentUser,
        IRepository repository
    ) : IQueryHandler<GetFollowUpsDueTodayQuery, PagedResult<FollowUpDto>>
    {
        public async Task<PagedResult<FollowUpDto>> Handle(
            GetFollowUpsDueTodayQuery query,
            CancellationToken cancellationToken
        )
        {
            var timestamp = TimeZoneHelpers.ToUtc(query.Timestamp);
            var timeZone = TimeZoneHelpers.Resolve(query.TimeZone);
            var (beginningOfToday, beginningOfTomorrow) = TimeZoneHelpers.GetUtcDayRange(
                timestamp,
                timeZone
            );
            var employeeId = query.EmployeeId;

            await FollowUpGuards.EnsureCanViewPendingFor(
                currentUser,
                query.EmployeeId,
                repository.Employees.IsManagedBy,
                cancellationToken
            );

            logger.LogInformation(
                "{CurrentUserId} fetched follow-ups due {Date} for employee {EmployeeId} page {Page} with page size {PageSize}",
                currentUser.EmployeeId,
                beginningOfToday,
                employeeId,
                query.Page,
                query.PageSize
            );

            var followUps = await repository.FollowUps.GetDueBetweenForEmployee(
                employeeId,
                beginningOfToday,
                beginningOfTomorrow,
                query.Page,
                query.PageSize,
                cancellationToken
            );

            foreach (var followUp in followUps.Items)
            {
                followUp.IsOverdue = followUp.DueAt < timestamp;
            }

            return followUps;
        }
    }
}
