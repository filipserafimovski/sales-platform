using SalesPlatform.Domain.Entities;

namespace SalesPlatform.Application.Repositories
{
    public interface IOrderItemRepository
    {
        Task<long> Create(OrderItem item);

        Task<IReadOnlyList<OrderItem>> GetByOrderId(long orderId);

        Task DeleteByOrderId(long orderId);

        Task<OrderItem?> GetById(long id);

        Task<int> Delete(long id);
    }
}
