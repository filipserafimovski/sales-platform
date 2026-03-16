using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Application.Order;
using SalesPlatform.Application.OrderItem.Queries;
using SalesPlatform.Domain.Repositories;
using Entities = SalesPlatform.Domain.Entities;

namespace SalesPlatform.Application.OrderItem.Handlers
{
    public class GetOrderItemsByOrderIdHandler(
        ILogger<GetOrderItemsByOrderIdHandler> logger,
        ICurrentUser currentUser,
        IOrderItemRepository orderItemRepo,
        IOrderRepository orderRepo,
        IEmployeeRepository employeeRepo
    ) : IQueryHandler<GetOrderItemsByOrderIdQuery, IReadOnlyList<Entities.OrderItem>>
    {
        public async Task<IReadOnlyList<Entities.OrderItem>> Handle(
            GetOrderItemsByOrderIdQuery query
        )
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
