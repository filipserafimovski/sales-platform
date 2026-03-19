using SalesPlatform.Application.FollowUps.DTOs;
using SalesPlatform.Domain.Entities;

namespace SalesPlatform.Application.Repositories
{
    public interface IFollowUpRepository
    {
        Task<long> Create(FollowUp followUp);

        Task<FollowUp?> GetById(long id);

        Task<FollowUpDto?> GetDtoById(long id);

        Task<IReadOnlyList<FollowUpDto>> GetByLeadId(long leadId);

        Task<IReadOnlyList<FollowUpDto>> GetPendingByAssignedTo(long employeeId);

        Task Update(FollowUp followUp);

        Task MarkCompleted(long id, DateTime completedAt);

        Task<int> Delete(long id);

        Task<IReadOnlyList<FollowUpDto>> GetDueBetween(long employeeId, DateTime from, DateTime to);
    }
}
