using SalesPlatform.Application.Order;
using SalesPlatform.Domain.Repositories;
using SalesPlatform.Application.Abstractions;
using Entities = SalesPlatform.Domain.Entities;
using SalesPlatform.Application.OrderItem.Queries;

namespace SalesPlatform.Application.OrderItem.Handlers
{
    public class GetOrderItemsByOrderIdHandler(
        ICurrentUser currentUser, 
        IOrderItemRepository orderItemRepo,
        IOrderRepository orderRepo,
        IEmployeeRepository employeeRepo
    ) : IQueryHandler<GetOrderItemsByOrderIdQuery, IReadOnlyList<Entities.OrderItem>>
    {
        public async Task<IReadOnlyList<Entities.OrderItem>> Handle(GetOrderItemsByOrderIdQuery query)
        {
            var order = await orderRepo.GetById(query.OrderId)
                ?? throw new InvalidOperationException($"Order with Id = {query.OrderId} not found");

            await OrderGuards.EnsureCanView(
                currentUser,
                order,
                employeeRepo.IsManagedBy
            );

            return await orderItemRepo.GetByOrderId(query.OrderId);
        }
    }
}
