using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.FollowUp.Queries;
using SalesPlatform.Domain.Entities;
using SalesPlatform.Domain.Repositories;

namespace SalesPlatform.Application.FollowUp.Handlers
{
    public class GetFollowUpsDueTodayHandler(
        ICurrentUser currentUser,
        IFollowUpRepository followUpRepo
    ) : IQueryHandler<GetFollowUpsDueTodayQuery, IReadOnlyList<FollowUpComposite>>
    {
        public async Task<IReadOnlyList<FollowUpComposite>> Handle(GetFollowUpsDueTodayQuery query)
        {
            return await followUpRepo.GetDueToday(currentUser.EmployeeId);
        }
    }
}
