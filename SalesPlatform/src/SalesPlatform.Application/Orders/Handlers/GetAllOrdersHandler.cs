using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions.Auth;
using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.Common.Pagination;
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
                "Employee {EmployeeId} is attempting to fetch all orders",
                currentUser.EmployeeId
            );

            return currentUser.Role switch
            {
                // Admin has access to all
                EmployeeRole.Admin => await repository.Orders.GetAll(
                    query.Page,
                    query.PageSize,
                    cancellationToken
                ),

                // Manager has access to orders created by his managed reps
                EmployeeRole.SalesManager => await repository.Orders.GetBySalesReps(
                    await repository.Employees.GetManagedSalesRepIds(
                        currentUser.EmployeeId,
                        cancellationToken
                    ),
                    query.Page,
                    query.PageSize,
                    cancellationToken
                ),

                // Sales rep has access to orders he created
                EmployeeRole.SalesRep => await repository.Orders.GetBySalesReps(
                    [currentUser.EmployeeId],
                    query.Page,
                    query.PageSize,
                    cancellationToken
                ),

                // Default
                _ => throw new NotImplementedException(),
            };
        }
    }
}
