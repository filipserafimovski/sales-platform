using SalesPlatform.Domain.Entities;

namespace SalesPlatform.Application.Repositories
{
    public interface IOrderRepository
    {
        Task<long> Create(Order order);

        Task<IReadOnlyList<Order>> GetAll();

        Task<Order?> GetById(long id);

        Task<IReadOnlyList<Order>> GetByCompanyId(long companyId);

        Task<int> Delete(long id);

        Task<IReadOnlyList<Order>> GetBySalesReps(IReadOnlyList<long> salesRepIds);

        Task<int> UpdateTotalAmount(long orderId, decimal totalAmount);

        Task<bool> ExistsForLead(long leadId);
    }
}
