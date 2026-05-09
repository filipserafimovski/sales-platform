using SalesPlatform.Application.Common.Pagination;
using SalesPlatform.Application.Common.Sorting;
using SalesPlatform.Application.NoCallList.DTOs;
using SalesPlatform.Domain.Entities;

namespace SalesPlatform.Application.Abstractions.Repositories
{
    public interface INoCallListRepository
    {
        Task<NoCallListEntry?> GetByContactId(long contactId, CancellationToken cancellationToken);

        Task<NoCallListEntry?> GetByCompanyId(long companyId, CancellationToken cancellationToken);

        Task<long> AddContactEntry(
            long contactId,
            string reason,
            long createdBy,
            CancellationToken cancellationToken
        );

        Task<long> AddCompanyEntry(
            long companyId,
            string reason,
            long createdBy,
            CancellationToken cancellationToken
        );

        Task HardDeleteEntry(long entryId, CancellationToken cancellationToken);

        Task<int> HardDeleteByContactId(long contactId, CancellationToken cancellationToken);

        Task<int> HardDeleteByCompanyId(long companyId, CancellationToken cancellationToken);

        Task<bool> IsContactBlocked(long contactId, CancellationToken cancellationToken);

        Task<bool> IsCompanyBlocked(long companyId, CancellationToken cancellationToken);

        Task<int> UpdateExpiresAt(
            long contactId,
            DateTime expiresAt,
            CancellationToken cancellationToken
        );

        Task<int> RemoveExpiringToday(CancellationToken cancellationToken);

        Task<PagedResult<NoCallListEntryDto>> GetAll(
            int page,
            int pageSize,
            string? search,
            CancellationToken cancellationToken,
            string? sortBy = null,
            SortDirection sortDirection = SortDirection.Desc
        );
    }
}
