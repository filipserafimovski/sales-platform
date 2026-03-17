using SalesPlatform.Domain.Entities;
using SalesPlatform.Domain.Enums;

namespace SalesPlatform.Application.Repositories
{
    public interface ILeadRepository
    {
        Task<long> Create(Lead lead);

        Task<Lead?> GetById(long id);

        Task<IReadOnlyList<Lead>> GetByContactId(long contactId);

        Task<IReadOnlyList<Lead>> GetBySalesRepId(long salesRepId);

        Task UpdateStatus(long id, LeadStatus status);

        Task<int> Delete(long id);
    }
}
