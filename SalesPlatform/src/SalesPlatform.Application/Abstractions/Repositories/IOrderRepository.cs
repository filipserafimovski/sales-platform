using SalesPlatform.Application.Orders.DTOs;
using SalesPlatform.Domain.Entities;

namespace SalesPlatform.Application.Abstractions.Repositories
{
    public interface IOrderRepository
    {
        Task<long> Create(Order order, CancellationToken cancellationToken);

        Task<IReadOnlyList<OrderDto>> GetAll(CancellationToken cancellationToken);

        Task<Order?> GetById(long id, CancellationToken cancellationToken);

        Task<OrderDto?> GetDtoById(long id, CancellationToken cancellationToken);

        Task<IReadOnlyList<OrderDto>> GetByCompanyId(
            long companyId,
            CancellationToken cancellationToken
        );

        Task<int> Delete(long id, CancellationToken cancellationToken);

        Task<IReadOnlyList<OrderDto>> GetBySalesReps(
            IReadOnlyList<long> salesRepIds,
            CancellationToken cancellationToken
        );

        Task<int> UpdateTotalAmount(
            long orderId,
            decimal totalAmount,
            CancellationToken cancellationToken
        );

        Task<bool> ExistsForLead(long leadId, CancellationToken cancellationToken);
    }
}
