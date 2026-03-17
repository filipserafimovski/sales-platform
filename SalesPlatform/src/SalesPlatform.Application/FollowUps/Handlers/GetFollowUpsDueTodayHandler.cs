using System.Globalization;
using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.FollowUps.Queries;
using SalesPlatform.Application.Repositories;
using SalesPlatform.Domain.Entities;

namespace SalesPlatform.Application.FollowUps.Handlers
{
    public class GetFollowUpsDueTodayHandler(
        ILogger<GetFollowUpsDueTodayHandler> logger,
        ICurrentUser currentUser,
        IFollowUpRepository followUpRepo
    ) : IQueryHandler<GetFollowUpsDueTodayQuery, IReadOnlyList<FollowUpComposite>>
    {
        public async Task<IReadOnlyList<FollowUpComposite>> Handle(GetFollowUpsDueTodayQuery query)
        {
            logger.LogInformation(
                "{EmployeeId} fetched all his follow ups due {Date}",
                currentUser.EmployeeId,
                DateTime.UtcNow.ToString(CultureInfo.InvariantCulture)
            );

            return await followUpRepo.GetDueToday(currentUser.EmployeeId);
        }
    }
}
