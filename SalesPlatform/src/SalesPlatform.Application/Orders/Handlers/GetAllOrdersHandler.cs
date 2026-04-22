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
                return await repository.Orders.GetByLeadId(
                    query.LeadId.Value,
                    query.Page,
                    query.PageSize,
                    cancellationToken
                );
            }

            if (query.SalesRepId.HasValue)
            {
                return await repository.Orders.GetBySalesReps(
                    [query.SalesRepId.Value],
                    query.Page,
                    query.PageSize,
                    cancellationToken
                );
            }

            if (query.ManagerId.HasValue)
            {
                return await repository.Orders.GetBySalesReps(
                    await repository.Employees.GetManagedSalesRepIds(
                        query.ManagerId.Value,
                        cancellationToken
                    ),
                    query.Page,
                    query.PageSize,
                    cancellationToken
                );
            }

            return await repository.Orders.GetAll(query.Page, query.PageSize, cancellationToken);
        }

        private async Task<PagedResult<OrderDto>> GetManagerOrders(
            GetAllOrdersQuery query,
            CancellationToken cancellationToken
        )
        {
            if (query.LeadId.HasValue)
            {
                var orderPage = await repository.Orders.GetByLeadId(
                    query.LeadId.Value,
                    query.Page,
                    query.PageSize,
                    cancellationToken
                );

                if (orderPage.Items.Count == 0)
                {
                    return orderPage;
                }

                var order = orderPage.Items[0];
                var isManaged = await repository.Employees.IsManagedBy(
                    order.SalesRepId,
                    currentUser.EmployeeId,
                    cancellationToken
                );

                if (!isManaged)
                {
                    throw new ForbiddenException("You do not have access to this lead order.");
                }

                return orderPage;
            }

            if (query.ManagerId.HasValue && query.ManagerId.Value != currentUser.EmployeeId)
            {
                throw new ForbiddenException("You do not have access to this manager scope.");
            }

            if (query.SalesRepId.HasValue)
            {
                var isManaged = await repository.Employees.IsManagedBy(
                    query.SalesRepId.Value,
                    currentUser.EmployeeId,
                    cancellationToken
                );

                if (!isManaged)
                {
                    throw new ForbiddenException("You do not have access to this sales rep scope.");
                }

                return await repository.Orders.GetBySalesReps(
                    [query.SalesRepId.Value],
                    query.Page,
                    query.PageSize,
                    cancellationToken
                );
            }

            return await repository.Orders.GetBySalesReps(
                await repository.Employees.GetManagedSalesRepIds(
                    currentUser.EmployeeId,
                    cancellationToken
                ),
                query.Page,
                query.PageSize,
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
                var orderPage = await repository.Orders.GetByLeadId(
                    query.LeadId.Value,
                    query.Page,
                    query.PageSize,
                    cancellationToken
                );

                if (orderPage.Items.Count == 0)
                {
                    return orderPage;
                }

                if (orderPage.Items[0].SalesRepId != currentUser.EmployeeId)
                {
                    throw new ForbiddenException("You do not have access to this lead order.");
                }

                return orderPage;
            }

            if (
                query.ManagerId.HasValue
                || (query.SalesRepId.HasValue && query.SalesRepId.Value != currentUser.EmployeeId)
            )
            {
                throw new ForbiddenException("You do not have access to this order scope.");
            }

            return await repository.Orders.GetBySalesReps(
                [currentUser.EmployeeId],
                query.Page,
                query.PageSize,
                cancellationToken
            );
        }
    }
}
