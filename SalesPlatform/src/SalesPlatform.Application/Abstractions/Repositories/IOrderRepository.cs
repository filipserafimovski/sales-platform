using SalesPlatform.Application.Common.Pagination;
using SalesPlatform.Application.Common.Sorting;
using SalesPlatform.Application.Orders.DTOs;
using SalesPlatform.Domain.Entities;

namespace SalesPlatform.Application.Abstractions.Repositories
{
    public interface IOrderRepository
    {
        Task<long> Create(Order order, CancellationToken cancellationToken);

        Task<PagedResult<OrderDto>> GetAll(
            int page,
            int pageSize,
            string? search,
            CancellationToken cancellationToken,
            bool deletedOnly = false,
            string? sortBy = null,
            SortDirection sortDirection = SortDirection.Desc
        );

        Task<Order?> GetById(
            long id,
            CancellationToken cancellationToken,
            bool deletedOnly = false
        );

        Task<OrderDto?> GetDtoById(long id, CancellationToken cancellationToken);

        Task<PagedResult<OrderDto>> GetByCompanyId(
            long companyId,
            int page,
            int pageSize,
            CancellationToken cancellationToken,
            string? sortBy = null,
            SortDirection sortDirection = SortDirection.Desc
        );

        Task<int> SoftDelete(long id, CancellationToken cancellationToken);

        Task<int> Restore(long id, CancellationToken cancellationToken);

        Task<int> HardDelete(long id, CancellationToken cancellationToken);

        Task<int> SoftDeleteByLeadId(long leadId, CancellationToken cancellationToken);

        Task<int> HardDeleteByLeadId(long leadId, CancellationToken cancellationToken);

        Task<PagedResult<OrderDto>> GetBySalesReps(
            IReadOnlyList<long> salesRepIds,
            int page,
            int pageSize,
            string? search,
            CancellationToken cancellationToken,
            string? sortBy = null,
            SortDirection sortDirection = SortDirection.Desc
        );

        Task<PagedResult<OrderDto>> GetByLeadId(
            long leadId,
            int page,
            int pageSize,
            CancellationToken cancellationToken,
            string? sortBy = null,
            SortDirection sortDirection = SortDirection.Desc
        );

        Task<int> UpdateTotalAmount(
            long orderId,
            decimal totalAmount,
            CancellationToken cancellationToken
        );

        Task<int> UpdateLockState(long orderId, bool isLocked, CancellationToken cancellationToken);

        Task<bool> ExistsForLead(long leadId, CancellationToken cancellationToken);
    }
}
