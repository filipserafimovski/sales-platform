using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Orders.DTOs;
using SalesPlatform.Application.Orders.Queries;
using SalesPlatform.Application.Repositories;
using SalesPlatform.Domain.Enums;

namespace SalesPlatform.Application.Orders.Handlers
{
    public class GetAllOrdersHandler(
        ILogger<GetAllOrdersHandler> logger,
        ICurrentUser currentUser,
        IRepository repository
    ) : IQueryHandler<GetAllOrdersQuery, IReadOnlyList<OrderDto>>
    {
        public async Task<IReadOnlyList<OrderDto>> Handle(
            GetAllOrdersQuery _,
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
                EmployeeRole.Admin => await repository.Orders.GetAll(cancellationToken),

                // Manager has access to orders created by his managed reps
                EmployeeRole.SalesManager => await repository.Orders.GetBySalesReps(
                    await repository.Employees.GetManagedSalesRepIds(
                        currentUser.EmployeeId,
                        cancellationToken
                    ),
                    cancellationToken
                ),

                // Sales rep has access to orders he created
                EmployeeRole.SalesRep => await repository.Orders.GetBySalesReps(
                    [currentUser.EmployeeId],
                    cancellationToken
                ),

                // Default
                _ => throw new NotImplementedException(),
            };
        }
    }
}
