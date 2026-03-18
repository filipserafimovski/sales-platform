using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Orders.DTOs;
using SalesPlatform.Application.Orders.Helpers;
using SalesPlatform.Application.Orders.Queries;
using SalesPlatform.Application.Repositories;
using SalesPlatform.Domain.Enums;

namespace SalesPlatform.Application.Orders.Handlers
{
    public class GetAllOrdersHandler(
        ILogger<GetAllOrdersHandler> logger,
        ICurrentUser currentUser,
        IOrderRepository orderRepo,
        IEmployeeRepository employeeRepo
    ) : IQueryHandler<GetAllOrdersQuery, IReadOnlyList<OrderDto>>
    {
        public async Task<IReadOnlyList<OrderDto>> Handle(GetAllOrdersQuery _)
        {
            logger.LogDebug(
                "Employee {EmployeeId} is attempting to fetch all orders",
                currentUser.EmployeeId
            );

            var orders = currentUser.Role switch
            {
                // Admin has access to all
                EmployeeRole.Admin => await orderRepo.GetAll(),

                // Manager has access to orders created by his managed reps
                EmployeeRole.SalesManager => await orderRepo.GetBySalesReps(
                    await employeeRepo.GetManagedSalesRepIds(currentUser.EmployeeId)
                ),

                // Sales rep has access to orders he created
                EmployeeRole.SalesRep => await orderRepo.GetBySalesReps([currentUser.EmployeeId]),

                // Default
                _ => throw new NotImplementedException(),
            };

            return orders.Select(o => o.ToDto()).ToList();
        }
    }
}
