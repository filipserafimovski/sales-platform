using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Application.Leads.Queries;
using SalesPlatform.Domain.Entities;
using SalesPlatform.Domain.Repositories;

namespace SalesPlatform.Application.Leads.Handlers
{
    public class GetLeadsByContactIdHandler(
        ILogger<GetLeadsByContactIdHandler> logger,
        ICurrentUser currentUser,
        ILeadRepository leadRepo,
        IContactRepository contactRepo
    ) : IQueryHandler<GetLeadsByContactIdQuery, IReadOnlyList<Lead>>
    {
        public async Task<IReadOnlyList<Lead>> Handle(GetLeadsByContactIdQuery query)
        {
            LeadGuards.EnsureCanViewByContact(currentUser);

            var contact = await contactRepo.GetById(query.ContactId);
            if (contact == null)
            {
                throw new NotFoundException($"Contact with Id = {query.ContactId} not found");
            }

            logger.LogInformation(
                "Leads originating from contact {ContactId} fetched by {EmployeeId}",
                query.ContactId,
                currentUser.EmployeeId
            );

            return await leadRepo.GetByContactId(query.ContactId);
        }
    }
}
