using SalesPlatform.Domain.Repositories;
using Entities = SalesPlatform.Domain.Entities;
using SalesPlatform.Application.FollowUp.Queries;

namespace SalesPlatform.Application.FollowUp.Handlers
{
    public class GetPendingFollowUpsByEmployeeIdHandler(IFollowUpRepository repo)
    {
        private readonly IFollowUpRepository _repo = repo;

        public Task<IReadOnlyList<Entities.FollowUp>> Handle(GetPendingFollowUpsByEmployeeQuery query)
        {
            return _repo.GetPendingByAssignedTo(query.EmployeeId);
        }
    }
}
