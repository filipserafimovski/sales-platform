using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Application.Order.Queries;
using SalesPlatform.Domain.Repositories;
using Entities = SalesPlatform.Domain.Entities;

namespace SalesPlatform.Application.Order.Handlers
{
    public class GetOrderByIdHandler(
        ILogger<GetOrderByIdHandler> logger,
        ICurrentUser currentUser,
        IOrderRepository orderRepo,
        IEmployeeRepository employeeRepo
    ) : IQueryHandler<GetOrderByIdQuery, Entities.Order>
    {
        public async Task<Entities.Order> Handle(GetOrderByIdQuery query)
        {
            var order =
                await orderRepo.GetById(query.Id)
                ?? throw new NotFoundException($"Order with Id = {query.Id} not found");

            await OrderGuards.EnsureCanView(currentUser, order, employeeRepo.IsManagedBy);

            logger.LogInformation(
                "Order {OrderId} fetched by employee {EmployeeId}",
                query.Id,
                currentUser.EmployeeId
            );

            return order;
        }
    }
}
