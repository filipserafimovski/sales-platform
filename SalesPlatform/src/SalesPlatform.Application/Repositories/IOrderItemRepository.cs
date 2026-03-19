using SalesPlatform.Application.OrderItems.DTOs;
using SalesPlatform.Domain.Entities;

namespace SalesPlatform.Application.Repositories
{
    public interface IOrderItemRepository
    {
        Task<long> Create(OrderItem item);

        Task<IReadOnlyList<OrderItemDto>> GetByOrderId(long orderId);

        Task DeleteByOrderId(long orderId);

        Task<OrderItem?> GetById(long id);

        Task<OrderItemDto?> GetDtoById(long id);

        Task<int> Delete(long id);
    }
}
