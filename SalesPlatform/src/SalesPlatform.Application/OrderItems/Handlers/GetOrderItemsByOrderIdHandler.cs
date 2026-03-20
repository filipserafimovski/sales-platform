using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Application.OrderItems.DTOs;
using SalesPlatform.Application.OrderItems.Queries;
using SalesPlatform.Application.Orders;
using SalesPlatform.Application.Repositories;

namespace SalesPlatform.Application.OrderItems.Handlers
{
    public class GetOrderItemsByOrderIdHandler(
        ILogger<GetOrderItemsByOrderIdHandler> logger,
        ICurrentUser currentUser,
        IOrderItemRepository orderItemRepo,
        IOrderRepository orderRepo,
        IEmployeeRepository employeeRepo
    ) : IQueryHandler<GetOrderItemsByOrderIdQuery, IReadOnlyList<OrderItemDto>>
    {
        public async Task<IReadOnlyList<OrderItemDto>> Handle(
            GetOrderItemsByOrderIdQuery query,
            CancellationToken cancellationToken
        )
        {
            var order =
                await orderRepo.GetById(query.OrderId, cancellationToken)
                ?? throw new NotFoundException($"Order with Id = {query.OrderId} not found");

            await OrderGuards.EnsureCanView(currentUser, order, employeeRepo.IsManagedBy);

            logger.LogInformation(
                "Employee {EmployeeId} is fetching orderItems for order {OrderId}",
                currentUser.EmployeeId,
                query.OrderId
            );

            return await orderItemRepo.GetByOrderId(query.OrderId, cancellationToken);
        }
    }
}
