using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Application.Leads.Queries;
using SalesPlatform.Application.Repositories;
using SalesPlatform.Domain.Entities;

namespace SalesPlatform.Application.Leads.Handlers
{
    public class GetLeadByIdHandler(
        ILogger<GetLeadByIdHandler> logger,
        ICurrentUser currentUser,
        ILeadRepository repo
    ) : IQueryHandler<GetLeadByIdQuery, Lead>
    {
        public async Task<Lead> Handle(GetLeadByIdQuery query)
        {
            var lead =
                await repo.GetById(query.Id)
                ?? throw new NotFoundException($"Lead with Id = {query.Id} not found");

            LeadGuards.EnsureCanViewLead(currentUser, lead);

            logger.LogInformation(
                "Lead {LeadId} fetched by employee {EmployeeId}",
                query.Id,
                currentUser.EmployeeId
            );

            return lead;
        }
    }
}
