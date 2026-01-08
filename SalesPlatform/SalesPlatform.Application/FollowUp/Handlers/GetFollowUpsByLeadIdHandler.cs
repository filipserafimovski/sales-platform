using SalesPlatform.Domain.Repositories;
using SalesPlatform.Application.Abstractions;
using Entities = SalesPlatform.Domain.Entities;
using SalesPlatform.Application.FollowUp.Queries;

namespace SalesPlatform.Application.FollowUp.Handlers
{
    public class GetFollowUpsByLeadIdHandler
    (
        ICurrentUser currentUser, 
        IFollowUpRepository followUpRepo, 
        ILeadRepository leadRepo
    )
    {
        private readonly ICurrentUser _currentUser = currentUser;
        private readonly IFollowUpRepository _followUpRepo = followUpRepo;
        private readonly ILeadRepository _leadRepo = leadRepo;

        public async Task<IReadOnlyList<Entities.FollowUp>> Handle(GetFollowUpsByLeadIdQuery query)
        {
            var lead = await _leadRepo.GetById(query.LeadId)
                ?? throw new InvalidOperationException($"Lead with Id={query.LeadId} not found");

            FollowUpGuards.EnsureCanViewFollowUpHistoryFor(_currentUser, lead.SalesRepId);

            return await _followUpRepo.GetByLeadId(query.LeadId);
        }
    }
}
