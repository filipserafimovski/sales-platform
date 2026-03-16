using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Application.FollowUp.Queries;
using SalesPlatform.Domain.Repositories;
using Entities = SalesPlatform.Domain.Entities;

namespace SalesPlatform.Application.FollowUp.Handlers
{
    public class GetFollowUpsByLeadIdHandler(
        ILogger<GetFollowUpsByLeadIdHandler> logger,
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

            logger.LogInformation(
                "{EmployeeId} fetched all follow-ups for lead {LeadId}",
                currentUser.EmployeeId,
                query.LeadId
            );

            return await followUpRepo.GetByLeadId(query.LeadId);
        }
    }
}
