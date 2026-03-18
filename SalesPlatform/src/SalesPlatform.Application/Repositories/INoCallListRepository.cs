using SalesPlatform.Application.NoCallList.DTOs;
using SalesPlatform.Domain.Entities;

namespace SalesPlatform.Application.Repositories
{
    public interface INoCallListRepository
    {
        Task<NoCallListEntry?> GetByContactId(long contactId);

        Task<NoCallListEntry?> GetByCompanyId(long companyId);

        Task<long> AddContactEntry(long contactId, string reason, long createdBy);

        Task<long> AddCompanyEntry(long companyId, string reason, long createdBy);

        Task RemoveEntry(long entryId);

        Task<bool> IsContactBlocked(long contactId);

        Task<bool> IsCompanyBlocked(long companyId);

        Task<int> UpdateExpiresAt(long contactId, DateTime expiresAt);

        Task<int> RemoveExpiringToday();

        Task<IReadOnlyList<NoCallListEntryDto>> GetAll();
    }
}
