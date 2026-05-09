using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions.Auth;
using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.Common.Pagination;
using SalesPlatform.Application.Orders.DTOs;
using SalesPlatform.Application.Orders.Queries;

namespace SalesPlatform.Application.Orders.Handlers
{
    public class GetSoftDeletedOrdersHandler(
        ILogger<GetSoftDeletedOrdersHandler> logger,
        ICurrentUser currentUser,
        IRepository repository
    ) : IQueryHandler<GetSoftDeletedOrdersQuery, PagedResult<OrderDto>>
    {
        public async Task<PagedResult<OrderDto>> Handle(
            GetSoftDeletedOrdersQuery query,
            CancellationToken cancellationToken
        )
        {
            OrderGuards.EnsureCanDelete(currentUser);

            logger.LogDebug(
                "Soft-deleted orders fetched by employee {EmployeeId}",
                currentUser.EmployeeId
            );

            return await repository.Orders.GetAll(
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
