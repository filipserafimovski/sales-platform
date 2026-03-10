using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Application.FollowUp.Queries;
using SalesPlatform.Domain.Repositories;
using Entities = SalesPlatform.Domain.Entities;

namespace SalesPlatform.Application.FollowUp.Handlers
{
    public class GetFollowUpsByLeadIdHandler(
        ICurrentUser currentUser,
        IFollowUpRepository followUpRepo,
        ILeadRepository leadRepo
    ) : IQueryHandler<GetFollowUpsByLeadIdQuery, IReadOnlyList<Entities.FollowUp>>
    {
        public async Task<IReadOnlyList<Entities.FollowUp>> Handle(GetFollowUpsByLeadIdQuery query)
        {
            var lead =
                await leadRepo.GetById(query.LeadId)
                ?? throw new NotFoundException($"Lead with Id = {query.LeadId} not found");

            FollowUpGuards.EnsureCanViewFollowUpHistoryFor(currentUser, lead.SalesRepId);

            return await followUpRepo.GetByLeadId(query.LeadId);
        }
    }
}
