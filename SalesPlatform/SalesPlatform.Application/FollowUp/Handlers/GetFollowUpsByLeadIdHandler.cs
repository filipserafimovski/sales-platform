using SalesPlatform.Domain.Repositories;
using Entities = SalesPlatform.Domain.Entities;
using SalesPlatform.Application.FollowUp.Queries;

namespace SalesPlatform.Application.FollowUp.Handlers
{
    public class GetFollowUpsByLeadIdHandler(IFollowUpRepository repo)
    {
        private readonly IFollowUpRepository _repo = repo;

        public Task<IReadOnlyList<Entities.FollowUp>> Handle(GetFollowUpsByLeadIdQuery query)
        {
            return _repo.GetByLeadId(query.LeadId);
        }
    }
}
