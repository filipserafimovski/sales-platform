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
        public async Task<IReadOnlyList<FollowUpDto>> Handle(GetFollowUpsDueTodayQuery query)
        {
            logger.LogInformation(
                "{EmployeeId} fetched all his follow ups due {Date}",
                currentUser.EmployeeId,
                DateTime.UtcNow
            );

            return await followUpRepo.GetDueToday(currentUser.EmployeeId);
        }
    }
}
