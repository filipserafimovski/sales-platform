using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Application.Lead.Queries;
using SalesPlatform.Domain.Repositories;
using Entities = SalesPlatform.Domain.Entities;

namespace SalesPlatform.Application.Lead.Handlers
{
    public class GetLeadByIdHandler(
        ILogger<GetLeadByIdHandler> logger,
        ICurrentUser currentUser,
        ILeadRepository repo
    ) : IQueryHandler<GetLeadByIdQuery, Entities.Lead>
    {
        public async Task<Entities.Lead> Handle(GetLeadByIdQuery query)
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
