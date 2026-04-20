using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions.Auth;
using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.Common.Pagination;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Application.Leads.DTOs;
using SalesPlatform.Application.Leads.Queries;

namespace SalesPlatform.Application.Leads.Handlers
{
    public class GetLeadsByContactIdHandler(
        ILogger<GetLeadsByContactIdHandler> logger,
        ICurrentUser currentUser,
        IRepository repository
    ) : IQueryHandler<GetLeadsByContactIdQuery, PagedResult<LeadDto>>
    {
        public async Task<PagedResult<LeadDto>> Handle(
            GetLeadsByContactIdQuery query,
            CancellationToken cancellationToken
        )
        {
            LeadGuards.EnsureCanViewByContact(currentUser);

            var contact = await repository.Contacts.GetById(query.ContactId, cancellationToken);
            if (contact == null)
            {
                throw new NotFoundException($"Contact with Id = {query.ContactId} not found");
            }

            logger.LogInformation(
                "Leads originating from contact {ContactId} fetched by {EmployeeId}",
                query.ContactId,
                currentUser.EmployeeId
            );

            return await repository.Leads.GetByContactId(
                query.ContactId,
                query.Page,
                query.PageSize,
                cancellationToken
            );
        }
    }
}
