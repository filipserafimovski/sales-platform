using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Application.Leads.DTOs;
using SalesPlatform.Application.Leads.Queries;
using SalesPlatform.Application.Repositories;

namespace SalesPlatform.Application.Leads.Handlers
{
    public class GetLeadByIdHandler(
        ILogger<GetLeadByIdHandler> logger,
        ICurrentUser currentUser,
        IRepository repository
    ) : IQueryHandler<GetLeadByIdQuery, LeadDto>
    {
        public async Task<LeadDto> Handle(
            GetLeadByIdQuery query,
            CancellationToken cancellationToken
        )
        {
            var lead =
                await repository.Leads.GetById(query.Id, cancellationToken)
                ?? throw new NotFoundException($"Lead with Id = {query.Id} not found");

            LeadGuards.EnsureCanViewLead(currentUser, lead);

            logger.LogInformation(
                "Lead {LeadId} fetched by employee {EmployeeId}",
                query.Id,
                currentUser.EmployeeId
            );

            return await repository.Leads.GetDtoById(query.Id, cancellationToken)
                ?? throw new NotFoundException($"Lead with Id = {query.Id} not found");
        }
    }
}
