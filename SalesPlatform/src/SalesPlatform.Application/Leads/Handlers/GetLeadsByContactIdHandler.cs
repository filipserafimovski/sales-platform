using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Application.Leads.DTOs;
using SalesPlatform.Application.Leads.Queries;
using SalesPlatform.Application.Repositories;

namespace SalesPlatform.Application.Leads.Handlers
{
    public class GetLeadsByContactIdHandler(
        ILogger<GetLeadsByContactIdHandler> logger,
        ICurrentUser currentUser,
        ILeadRepository leadRepo,
        IContactRepository contactRepo
    ) : IQueryHandler<GetLeadsByContactIdQuery, IReadOnlyList<LeadDto>>
    {
        public async Task<IReadOnlyList<LeadDto>> Handle(
            GetLeadsByContactIdQuery query,
            CancellationToken cancellationToken
        )
        {
            LeadGuards.EnsureCanViewByContact(currentUser);

            var contact = await contactRepo.GetById(query.ContactId, cancellationToken);
            if (contact == null)
            {
                throw new NotFoundException($"Contact with Id = {query.ContactId} not found");
            }

            logger.LogInformation(
                "Leads originating from contact {ContactId} fetched by {EmployeeId}",
                query.ContactId,
                currentUser.EmployeeId
            );

            return await leadRepo.GetByContactId(query.ContactId, cancellationToken);
        }
    }
}
