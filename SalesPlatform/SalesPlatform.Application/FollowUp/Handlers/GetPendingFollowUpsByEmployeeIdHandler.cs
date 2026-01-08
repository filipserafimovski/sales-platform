using SalesPlatform.Domain.Repositories;
using SalesPlatform.Application.Abstractions;
using Entities = SalesPlatform.Domain.Entities;
using SalesPlatform.Application.FollowUp.Queries;

namespace SalesPlatform.Application.FollowUp.Handlers
{
    public class GetPendingFollowUpsByEmployeeIdHandler(
        ICurrentUser currentUser, 
        IFollowUpRepository repo
    )
    {
        private readonly ICurrentUser _currentUser = currentUser;
        private readonly IFollowUpRepository _repo = repo;

        public Task<IReadOnlyList<Entities.FollowUp>> Handle(GetPendingFollowUpsByEmployeeQuery query)
        {
            FollowUpGuards.EnsureCanViewPendingFor(_currentUser, query.EmployeeId);
            return _repo.GetPendingByAssignedTo(query.EmployeeId);
        }
    }
}
