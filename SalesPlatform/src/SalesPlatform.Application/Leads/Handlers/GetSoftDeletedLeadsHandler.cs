using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions.Auth;
using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.Common.Pagination;
using SalesPlatform.Application.Leads.DTOs;
using SalesPlatform.Application.Leads.Queries;

namespace SalesPlatform.Application.Leads.Handlers
{
    public class GetSoftDeletedLeadsHandler(
        ILogger<GetSoftDeletedLeadsHandler> logger,
        ICurrentUser currentUser,
        IRepository repository
    ) : IQueryHandler<GetSoftDeletedLeadsQuery, PagedResult<LeadDto>>
    {
        public async Task<PagedResult<LeadDto>> Handle(
            GetSoftDeletedLeadsQuery query,
            CancellationToken cancellationToken
        )
        {
            LeadGuards.EnsureCanDelete(currentUser);

            logger.LogDebug(
                "Soft-deleted leads fetched by employee {EmployeeId}",
                currentUser.EmployeeId
            );

            return await repository.Leads.GetAll(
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
