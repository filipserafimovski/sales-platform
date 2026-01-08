using SalesPlatform.Domain.Repositories;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Order.Queries;
using Entities = SalesPlatform.Domain.Entities;

namespace SalesPlatform.Application.Order.Handlers
{
    public class GetOrderByIdHandler
    (
        ICurrentUser currentUser, 
        IOrderRepository orderRepo,
        IEmployeeRepository employeeRepo
    )
    {
        private readonly ICurrentUser _currentUser = currentUser;
        private readonly IOrderRepository _orderRepo = orderRepo;
        private readonly IEmployeeRepository _employeeRepo = employeeRepo;

        public async Task<Entities.Order?> Handle(GetOrderByIdQuery query)
        {
            var order = await _orderRepo.GetById(query.Id) 
                ?? throw new InvalidOperationException($"Order with Id={query.Id} not found");

            await OrderGuards.EnsureCanView(
                _currentUser,
                order,
                _employeeRepo.IsManagedBy
            );

            return order;
        }
    }
}
