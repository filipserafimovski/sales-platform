using SalesPlatform.Application.Orders.DTOs;
using SalesPlatform.Domain.Entities;

namespace SalesPlatform.Application.Repositories
{
    public interface IOrderRepository
    {
        Task<long> Create(Order order);

        Task<IReadOnlyList<OrderDto>> GetAll();

        Task<Order?> GetById(long id);

        Task<OrderDto?> GetDtoById(long id);

        Task<IReadOnlyList<OrderDto>> GetByCompanyId(long companyId);

        Task<int> Delete(long id);

        Task<IReadOnlyList<OrderDto>> GetBySalesReps(IReadOnlyList<long> salesRepIds);

        Task<int> UpdateTotalAmount(long orderId, decimal totalAmount);

        Task<bool> ExistsForLead(long leadId);
    }
}
