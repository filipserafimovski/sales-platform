using SalesPlatform.Application.Common.Pagination;
using SalesPlatform.Application.FollowUps.DTOs;
using SalesPlatform.Domain.Entities;

namespace SalesPlatform.Application.Abstractions.Repositories
{
    public interface IFollowUpRepository
    {
        Task<long> Create(FollowUp followUp, CancellationToken cancellationToken);

        Task<FollowUp?> GetById(long id, CancellationToken cancellationToken);

        Task<FollowUpDto?> GetDtoById(long id, CancellationToken cancellationToken);

        Task<PagedResult<FollowUpDto>> GetByLeadId(
            long leadId,
            int page,
            int pageSize,
            CancellationToken cancellationToken
        );

        Task<PagedResult<FollowUpDto>> GetPendingByAssignedTo(
            long employeeId,
            int page,
            int pageSize,
            DateTime? excludeFrom,
            DateTime? excludeTo,
            CancellationToken cancellationToken
        );

        Task Update(FollowUp followUp, CancellationToken cancellationToken);

        Task MarkCompleted(long id, DateTime completedAt, CancellationToken cancellationToken);

        Task<int> SoftDelete(long id, CancellationToken cancellationToken);

        Task<int> SoftDeleteByLeadId(long leadId, CancellationToken cancellationToken);

        Task<int> HardDeleteByLeadId(long leadId, CancellationToken cancellationToken);

        Task<PagedResult<FollowUpDto>> GetDueBetween(
            long employeeId,
            DateTime from,
            DateTime to,
            int page,
            int pageSize,
            CancellationToken cancellationToken
        );

        Task<PagedResult<FollowUpDto>> GetDueBetweenForEmployee(
            long employeeId,
            DateTime from,
            DateTime to,
            int page,
            int pageSize,
            CancellationToken cancellationToken
        );
    }
}
