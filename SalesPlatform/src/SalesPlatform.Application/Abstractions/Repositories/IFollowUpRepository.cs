using SalesPlatform.Application.FollowUps.DTOs;
using SalesPlatform.Domain.Entities;

namespace SalesPlatform.Application.Abstractions.Repositories
{
    public interface IFollowUpRepository
    {
        Task<long> Create(FollowUp followUp, CancellationToken cancellationToken);

        Task<FollowUp?> GetById(long id, CancellationToken cancellationToken);

        Task<FollowUpDto?> GetDtoById(long id, CancellationToken cancellationToken);

        Task<IReadOnlyList<FollowUpDto>> GetByLeadId(
            long leadId,
            CancellationToken cancellationToken
        );

        Task<IReadOnlyList<FollowUpDto>> GetPendingByAssignedTo(
            long employeeId,
            CancellationToken cancellationToken
        );

        Task Update(FollowUp followUp, CancellationToken cancellationToken);

        Task MarkCompleted(long id, DateTime completedAt, CancellationToken cancellationToken);

        Task<int> Delete(long id, CancellationToken cancellationToken);

        Task<IReadOnlyList<FollowUpDto>> GetDueBetween(
            long employeeId,
            DateTime from,
            DateTime to,
            CancellationToken cancellationToken
        );
    }
}
