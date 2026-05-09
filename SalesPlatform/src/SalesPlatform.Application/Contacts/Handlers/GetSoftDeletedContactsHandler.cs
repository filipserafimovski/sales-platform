using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions.Auth;
using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.Common.Pagination;
using SalesPlatform.Application.Contacts.DTOs;
using SalesPlatform.Application.Contacts.Queries;

namespace SalesPlatform.Application.Contacts.Handlers
{
    public class GetSoftDeletedContactsHandler(
        ILogger<GetSoftDeletedContactsHandler> logger,
        ICurrentUser currentUser,
        IRepository repository
    ) : IQueryHandler<GetSoftDeletedContactsQuery, PagedResult<ContactDto>>
    {
        public async Task<PagedResult<ContactDto>> Handle(
            GetSoftDeletedContactsQuery query,
            CancellationToken cancellationToken
        )
        {
            ContactGuards.EnsureCanDelete(currentUser);

            logger.LogDebug(
                "Soft-deleted contacts fetched by employee {EmployeeId}",
                currentUser.EmployeeId
            );

            return await repository.Contacts.GetAll(
                query.Page,
                query.PageSize,
                query.Search,
                cancellationToken,
                deletedOnly: true,
                sortBy: query.SortBy,
                sortDirection: query.SortDirection
            );
        }
    }
}
