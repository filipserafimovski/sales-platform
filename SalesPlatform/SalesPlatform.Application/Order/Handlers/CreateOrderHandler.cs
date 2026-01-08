using SalesPlatform.Domain.Repositories;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Order.Commands;
using Entities = SalesPlatform.Domain.Entities;

namespace SalesPlatform.Application.Order.Handlers
{
    public class CreateOrderHandler(ICurrentUser currentUser, IOrderRepository repo)
    {
        private readonly ICurrentUser _currentUser = currentUser;
        private readonly IOrderRepository _repo = repo;

        public Task<long> Handle(CreateOrderCommand command)
        {
            OrderGuards.EnsureCanCreate(_currentUser);

            var order = new Entities.Order
            {
                CompanyId = command.CompanyId,
                SalesRepId = command.SalesRepId,
                TotalAmount = command.TotalAmount,
                CreatedAt = DateTime.UtcNow
            };

            return _repo.Create(order);
        }
    }
}
