using SalesPlatform.Domain.Entities;

namespace SalesPlatform.Domain.Repositories
{
    public interface IFollowUpRepository
    {
        Task<long> Create(FollowUp followUp);

        Task<FollowUp?> GetById(long id);

        Task<IReadOnlyList<FollowUp>> GetByLeadId(long leadId);

        Task<IReadOnlyList<FollowUp>> GetPendingByAssignedTo(long employeeId);

        Task Update(FollowUp followUp);

        Task MarkCompleted(long id, DateTime completedAt);

        Task<int> Delete(long id);
        
        Task<IReadOnlyList<FollowUpComposite>> GetDueToday(long employeeId);
    }
}
