using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Application.FollowUps.DTOs;
using SalesPlatform.Application.FollowUps.Queries;
using SalesPlatform.Application.Repositories;

namespace SalesPlatform.Application.FollowUps.Handlers
{
    public class GetFollowUpsByLeadIdHandler(
        ILogger<GetFollowUpsByLeadIdHandler> logger,
        ICurrentUser currentUser,
        IFollowUpRepository followUpRepo,
        ILeadRepository leadRepo
    ) : IQueryHandler<GetFollowUpsByLeadIdQuery, IReadOnlyList<FollowUpDto>>
    {
        public async Task<IReadOnlyList<FollowUpDto>> Handle(
            GetFollowUpsByLeadIdQuery query,
            CancellationToken cancellationToken
        )
        {
            var lead =
                await leadRepo.GetById(query.LeadId, cancellationToken)
                ?? throw new NotFoundException($"Lead with Id = {query.LeadId} not found");

            FollowUpGuards.EnsureCanViewFollowUpHistoryFor(currentUser, lead.SalesRepId);

            logger.LogInformation(
                "{EmployeeId} fetched all follow-ups for lead {LeadId}",
                currentUser.EmployeeId,
                query.LeadId
            );

            return await followUpRepo.GetByLeadId(query.LeadId, cancellationToken);
        }
    }
}
