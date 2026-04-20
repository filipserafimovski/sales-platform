using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions.Auth;
using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.Common.Pagination;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Application.FollowUps.DTOs;
using SalesPlatform.Application.FollowUps.Queries;
using SalesPlatform.Domain.Enums;

namespace SalesPlatform.Application.FollowUps.Handlers
{
    public class GetFollowUpsByLeadIdHandler(
        ILogger<GetFollowUpsByLeadIdHandler> logger,
        ICurrentUser currentUser,
        IRepository repository
    ) : IQueryHandler<GetFollowUpsByLeadIdQuery, PagedResult<FollowUpDto>>
    {
        public async Task<PagedResult<FollowUpDto>> Handle(
            GetFollowUpsByLeadIdQuery query,
            CancellationToken cancellationToken
        )
        {
            var lead =
                await repository.Leads.GetById(query.LeadId, cancellationToken)
                ?? throw new NotFoundException($"Lead with Id = {query.LeadId} not found");

            if (
                currentUser.Role != EmployeeRole.SalesManager
                || !await repository.Employees.IsManagedBy(
                    lead.SalesRepId,
                    currentUser.EmployeeId,
                    cancellationToken
                )
            )
            {
                FollowUpGuards.EnsureCanViewFollowUpHistoryFor(currentUser, lead.SalesRepId);
            }

            logger.LogInformation(
                "{EmployeeId} fetched all follow-ups for lead {LeadId}",
                currentUser.EmployeeId,
                query.LeadId
            );

            return await repository.FollowUps.GetByLeadId(
                query.LeadId,
                query.Page,
                query.PageSize,
                cancellationToken
            );
        }
    }
}
