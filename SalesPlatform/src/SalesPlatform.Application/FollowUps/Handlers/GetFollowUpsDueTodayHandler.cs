using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.FollowUps.DTOs;
using SalesPlatform.Application.FollowUps.Queries;
using SalesPlatform.Application.Repositories;

namespace SalesPlatform.Application.FollowUps.Handlers
{
    public class GetFollowUpsDueTodayHandler(
        ILogger<GetFollowUpsDueTodayHandler> logger,
        ICurrentUser currentUser,
        IFollowUpRepository followUpRepo
    ) : IQueryHandler<GetFollowUpsDueTodayQuery, IReadOnlyList<FollowUpDto>>
    {
        public async Task<IReadOnlyList<FollowUpDto>> Handle(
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

            var followUps = await followUpRepo.GetDueBetween(
                currentUser.EmployeeId,
                beginningOfToday,
                beginningOfTomorrow,
                cancellationToken
            );

            foreach (var followUp in followUps)
            {
                followUp.IsOverdue = followUp.DueAt < timestamp;
            }

            return followUps;
        }
    }
}
