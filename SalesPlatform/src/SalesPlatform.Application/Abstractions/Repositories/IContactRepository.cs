using SalesPlatform.Application.Common.Pagination;
using SalesPlatform.Application.Contacts.DTOs;
using SalesPlatform.Domain.Entities;

namespace SalesPlatform.Application.Abstractions.Repositories
{
    public interface IContactRepository
    {
        Task<long> Create(Contact contact, CancellationToken cancellationToken);

        Task<Contact?> GetById(long id, CancellationToken cancellationToken);

        Task<ContactDto?> GetDtoById(long id, CancellationToken cancellationToken);

        Task<PagedResult<ContactDto>> GetByCompanyId(
            long companyId,
            int page,
            int pageSize,
            string? search,
            CancellationToken cancellationToken
        );

        Task<IReadOnlyList<long>> GetIdsByCompanyId(
            long companyId,
            CancellationToken cancellationToken,
            bool includeSoftDeleted = false
        );

        Task<int> Update(Contact contact, CancellationToken cancellationToken);

        Task<int> SoftDelete(long id, CancellationToken cancellationToken);

        Task<int> HardDelete(long id, CancellationToken cancellationToken);

        Task<Contact?> GetByEmail(string email, CancellationToken cancellationToken);

        Task<bool> ExistsSoftDeletedByEmail(string email, CancellationToken cancellationToken);

        Task<int> UpdateLastContactedOn(
            long id,
            DateTime lastContactedOn,
            CancellationToken cancellationToken
        );
    }
}
