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
    )
    {
        private readonly ICurrentUser _currentUser = currentUser;
        private readonly IOrderItemRepository _orderItemRepo = orderItemRepo;
        private readonly IOrderRepository _orderRepo = orderRepo;
        private readonly IEmployeeRepository _employeeRepo = employeeRepo;

        public async Task<IReadOnlyList<Entities.OrderItem>> Handle(GetOrderItemsByOrderIdQuery query)
        {
            var order = await _orderRepo.GetById(query.OrderId)
                ?? throw new InvalidOperationException($"Order with Id={query.OrderId} not found");

            await OrderGuards.EnsureCanView(
                _currentUser,
                order,
                _employeeRepo.IsManagedBy
            );

            return await _orderItemRepo.GetByOrderId(query.OrderId);
        }
    }
}
