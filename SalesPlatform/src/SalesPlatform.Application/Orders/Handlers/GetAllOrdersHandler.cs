using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions.Auth;
using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.Common.Pagination;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Application.Orders.DTOs;
using SalesPlatform.Application.Orders.Queries;
using SalesPlatform.Domain.Enums;

namespace SalesPlatform.Application.Orders.Handlers
{
    public class GetAllOrdersHandler(
        ILogger<GetAllOrdersHandler> logger,
        ICurrentUser currentUser,
        IRepository repository
    ) : IQueryHandler<GetAllOrdersQuery, PagedResult<OrderDto>>
    {
        public async Task<PagedResult<OrderDto>> Handle(
            GetAllOrdersQuery query,
            CancellationToken cancellationToken
        )
        {
            logger.LogDebug(
                "Employee {EmployeeId} is attempting to fetch orders page {Page} with page size {PageSize}. salesRepId={SalesRepId}, managerId={ManagerId}, leadId={LeadId}",
                currentUser.EmployeeId,
                query.Page,
                query.PageSize,
                query.SalesRepId,
                query.ManagerId,
                query.LeadId
            );

            return currentUser.Role switch
            {
                EmployeeRole.Admin => await GetAdminOrders(query, cancellationToken),
                EmployeeRole.SalesManager => await GetManagerOrders(query, cancellationToken),
                EmployeeRole.SalesRep => await GetSalesRepOrders(query, cancellationToken),
                _ => throw new ArgumentOutOfRangeException(),
            };
        }

        private async Task<PagedResult<OrderDto>> GetAdminOrders(
            GetAllOrdersQuery query,
            CancellationToken cancellationToken
        )
        {
            if (query.LeadId.HasValue)
            {
                return await GetLeadScopedOrders(query, cancellationToken);
            }

            return await GetOrdersForScope(
                query,
                () => ResolveAdminSalesRepIds(query, cancellationToken),
                cancellationToken
            );
        }

        private async Task<PagedResult<OrderDto>> GetManagerOrders(
            GetAllOrdersQuery query,
            CancellationToken cancellationToken
        )
        {
            if (query.LeadId.HasValue)
            {
                return await GetLeadScopedOrders(
                    query,
                    cancellationToken,
                    forbiddenMessage: "You do not have access to this lead order."
                );
            }

            if (query.ManagerId.HasValue)
            {
                OrderGuards.EnsureCanViewManagerScope(
                    currentUser,
                    query.ManagerId.Value,
                    "You do not have access to this manager scope."
                );
            }

            return await GetOrdersForScope(
                query,
                async () =>
                {
                    if (query.SalesRepId.HasValue)
                    {
                        await OrderGuards.EnsureCanViewSalesRepScope(
                            currentUser,
                            query.SalesRepId.Value,
                            repository.Employees.IsManagedBy,
                            cancellationToken,
                            "You do not have access to this sales rep scope."
                        );

                        return [query.SalesRepId.Value];
                    }

                    return await repository.Employees.GetManagedSalesRepIds(
                        currentUser.EmployeeId,
                        cancellationToken
                    );
                },
                cancellationToken
            );
        }

        private async Task<PagedResult<OrderDto>> GetSalesRepOrders(
            GetAllOrdersQuery query,
            CancellationToken cancellationToken
        )
        {
            if (query.LeadId.HasValue)
            {
                return await GetLeadScopedOrders(
                    query,
                    cancellationToken,
                    forbiddenMessage: "You do not have access to this lead order."
                );
            }

            if (
                query.ManagerId.HasValue
                || (query.SalesRepId.HasValue && query.SalesRepId.Value != currentUser.EmployeeId)
            )
            {
                throw new ForbiddenException("You do not have access to this order scope.");
            }

            return await GetOrdersForScope(
                query,
                () => Task.FromResult<IReadOnlyList<long>?>([currentUser.EmployeeId]),
                cancellationToken
            );
        }

        private async Task<IReadOnlyList<long>?> ResolveAdminSalesRepIds(
            GetAllOrdersQuery query,
            CancellationToken cancellationToken
        )
        {
            if (query.SalesRepId.HasValue)
            {
                return [query.SalesRepId.Value];
            }

            if (query.ManagerId.HasValue)
            {
                return await repository.Employees.GetManagedSalesRepIds(
                    query.ManagerId.Value,
                    cancellationToken
                );
            }

            return null;
        }

        private async Task<PagedResult<OrderDto>> GetLeadScopedOrders(
            GetAllOrdersQuery query,
            CancellationToken cancellationToken,
            string? forbiddenMessage = null
        )
        {
            var orderPage = await repository.Orders.GetByLeadId(
                query.LeadId!.Value,
                query.Page,
                query.PageSize,
                cancellationToken,
                sortBy: query.SortBy,
                sortDirection: query.SortDirection
            );

            if (orderPage.Items.Count == 0)
            {
                return orderPage;
            }

            if (!string.IsNullOrWhiteSpace(forbiddenMessage))
            {
                await EnsureCanViewLeadOrder(
                    orderPage.Items[0],
                    forbiddenMessage,
                    cancellationToken
                );
            }

            return orderPage;
        }

        private async Task EnsureCanViewLeadOrder(
            OrderDto order,
            string forbiddenMessage,
            CancellationToken cancellationToken
        )
        {
            if (currentUser.Role == EmployeeRole.SalesRep)
            {
                if (order.SalesRepId != currentUser.EmployeeId)
                {
                    throw new ForbiddenException(forbiddenMessage);
                }

                return;
            }

            await OrderGuards.EnsureCanViewSalesRepScope(
                currentUser,
                order.SalesRepId,
                repository.Employees.IsManagedBy,
                cancellationToken,
                forbiddenMessage
            );
        }

        private async Task<PagedResult<OrderDto>> GetOrdersForScope(
            GetAllOrdersQuery query,
            Func<Task<IReadOnlyList<long>?>> getSalesRepIds,
            CancellationToken cancellationToken
        )
        {
            if (query.LeadId.HasValue)
            {
                throw new InvalidOperationException("Lead scope must be handled separately.");
            }

            var salesRepIds = await getSalesRepIds();
            if (salesRepIds is null)
            {
                return await repository.Orders.GetAll(
                    query.Page,
                    query.PageSize,
                    query.Search,
                    cancellationToken,
                    sortBy: query.SortBy,
                    sortDirection: query.SortDirection
                );
            }

            return await repository.Orders.GetBySalesReps(
                salesRepIds,
                query.Page,
                query.PageSize,
                query.Search,
                cancellationToken,
                sortBy: query.SortBy,
                sortDirection: query.SortDirection
            );
        }
    }
}
