using SalesPlatform.Application.OrderItems.DTOs;
using SalesPlatform.Domain.Entities;

namespace SalesPlatform.Application.Abstractions.Repositories
{
    public interface IOrderItemRepository
    {
        Task<long> Create(OrderItem item, CancellationToken cancellationToken);

        Task<IReadOnlyList<OrderItemDto>> GetByOrderId(
            long orderId,
            CancellationToken cancellationToken
        );

        Task HardDeleteByOrderId(long orderId, CancellationToken cancellationToken);

        Task<int> HardDeleteByLeadId(long leadId, CancellationToken cancellationToken);

        Task<IReadOnlyList<long>> GetOrderIdsByProductId(
            long productId,
            CancellationToken cancellationToken
        );

        Task<int> HardDeleteByProductId(long productId, CancellationToken cancellationToken);

        Task<OrderItem?> GetById(long id, CancellationToken cancellationToken);

        Task<OrderItemDto?> GetDtoById(long id, CancellationToken cancellationToken);

        Task<int> HardDelete(long id, CancellationToken cancellationToken);
    }
}
