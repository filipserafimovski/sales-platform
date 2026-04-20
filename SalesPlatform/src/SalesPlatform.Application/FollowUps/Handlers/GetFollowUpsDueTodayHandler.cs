using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions.Auth;
using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Abstractions.Repositories;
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
            var timestamp = query.Timestamp;
            var beginningOfToday = timestamp.Date;
            var beginningOfTomorrow = beginningOfToday.AddDays(1);

            logger.LogInformation(
                "{EmployeeId} fetched all his follow ups due {Date}",
                currentUser.EmployeeId,
                beginningOfToday
            );

            var followUps = await repository.FollowUps.GetDueBetween(
                currentUser.EmployeeId,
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
