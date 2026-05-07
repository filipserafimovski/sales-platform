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
    public class GetContactLeadHistoryHandler(
        ILogger<GetContactLeadHistoryHandler> logger,
        ICurrentUser currentUser,
        IRepository repository
    ) : IQueryHandler<GetContactLeadHistoryQuery, PagedResult<ContactLeadHistoryDto>>
    {
        public async Task<PagedResult<ContactLeadHistoryDto>> Handle(
            GetContactLeadHistoryQuery query,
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
                "Lead history for contact {ContactId} fetched by employee {EmployeeId}",
                query.ContactId,
                currentUser.EmployeeId
            );

            return await repository.Leads.GetContactLeadHistory(
                query.ContactId,
                query.Page,
                query.PageSize,
                cancellationToken
            );
        }
    }
}
