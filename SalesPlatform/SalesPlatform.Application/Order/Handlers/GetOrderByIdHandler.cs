using SalesPlatform.Domain.Repositories;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Application.Order.Queries;
using Entities = SalesPlatform.Domain.Entities;

namespace SalesPlatform.Application.Order.Handlers
{
    public class GetOrderByIdHandler
    (
        ICurrentUser currentUser, 
        IOrderRepository orderRepo,
        IEmployeeRepository employeeRepo
    ) : IQueryHandler<GetOrderByIdQuery, Entities.Order?>
    {
        public async Task<Entities.Order?> Handle(GetOrderByIdQuery query)
        {
            var order = await orderRepo.GetById(query.Id) 
                ?? throw new NotFoundException($"Order with Id = {query.Id} not found");

            await OrderGuards.EnsureCanView(
                currentUser,
                order,
                employeeRepo.IsManagedBy
            );

            return order;
        }
    }
}
