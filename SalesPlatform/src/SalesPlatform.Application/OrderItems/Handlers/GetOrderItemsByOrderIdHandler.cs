using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Application.OrderItems.Queries;
using SalesPlatform.Application.Orders;
using SalesPlatform.Application.Repositories;
using SalesPlatform.Domain.Entities;

namespace SalesPlatform.Application.OrderItems.Handlers
{
    public class GetOrderItemsByOrderIdHandler(
        ILogger<GetOrderItemsByOrderIdHandler> logger,
        ICurrentUser currentUser,
        IOrderItemRepository orderItemRepo,
        IOrderRepository orderRepo,
        IEmployeeRepository employeeRepo
    ) : IQueryHandler<GetOrderItemsByOrderIdQuery, IReadOnlyList<OrderItem>>
    {
        public async Task<IReadOnlyList<OrderItem>> Handle(GetOrderItemsByOrderIdQuery query)
        {
            var order =
                await orderRepo.GetById(query.OrderId)
                ?? throw new NotFoundException($"Order with Id = {query.OrderId} not found");

            await OrderGuards.EnsureCanView(currentUser, order, employeeRepo.IsManagedBy);

            logger.LogInformation(
                "Employee {EmployeeId} is fetching orderItems for order {OrderId}",
                currentUser.EmployeeId,
                query.OrderId
            );

            return await orderItemRepo.GetByOrderId(query.OrderId);
        }
    }
}
