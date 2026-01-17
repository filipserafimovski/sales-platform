using SalesPlatform.Application.Order;
using SalesPlatform.Domain.Repositories;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Order.Helpers;
using SalesPlatform.Application.OrderItem.Commands;

namespace SalesPlatform.Application.OrderItem.Handlers
{
    public class DeleteOrderItemsByOrderIdHandler(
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

        public async Task Handle(DeleteOrderItemsByOrderIdCommand command)
        {
            var order = await _orderRepo.GetById(command.OrderId)
                ?? throw new InvalidOperationException("Order not found");

            await OrderGuards.EnsureCanView(
                _currentUser,
                order,
                _employeeRepo.IsManagedBy
            );

            await _orderItemRepo.DeleteByOrderId(command.OrderId);

            // Items deleted, reevaluate total
            await OrderTotalCalculator.Calculate(
                command.OrderId,
                _orderRepo,
                _orderItemRepo
            );
        }
    }
}
