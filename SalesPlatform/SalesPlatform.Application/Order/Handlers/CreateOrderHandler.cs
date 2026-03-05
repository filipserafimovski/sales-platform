using SalesPlatform.Domain.Repositories;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Order.Commands;
using Entities = SalesPlatform.Domain.Entities;

namespace SalesPlatform.Application.Order.Handlers
{
    public class CreateOrderHandler(ICurrentUser currentUser, IOrderRepository repo)
        : ICommandHandler<CreateOrderCommand, long>
    {
        public Task<long> Handle(CreateOrderCommand command)
        {
            OrderGuards.EnsureCanCreate(currentUser);

            var order = new Entities.Order
            {
                LeadId = command.LeadId,
                SalesRepId = command.SalesRepId,
                TotalAmount = 0,
                CreatedAt = DateTime.UtcNow
            };

            return repo.Create(order);
        }
    }
}
