using SalesPlatform.Domain.Repositories;
using SalesPlatform.Application.Abstractions;
using Entities = SalesPlatform.Domain.Entities;
using SalesPlatform.Application.FollowUp.Queries;

namespace SalesPlatform.Application.FollowUp.Handlers
{
    public class GetPendingFollowUpsByEmployeeIdHandler(
        ICurrentUser currentUser, 
        IFollowUpRepository repo
    ) : IQueryHandler<GetPendingFollowUpsByEmployeeQuery, IReadOnlyList<Entities.FollowUp>>
    {
        public Task<IReadOnlyList<Entities.FollowUp>> Handle(
            GetPendingFollowUpsByEmployeeQuery query
        )
        {
            FollowUpGuards.EnsureCanViewPendingFor(currentUser, query.EmployeeId);
            return repo.GetPendingByAssignedTo(query.EmployeeId);
        }
    }
}
