using SalesPlatform.Domain.Entities;

namespace SalesPlatform.Domain.Repositories
{
    public interface IContactRepository
    {
        Task<long> Create(Contact contact);

        Task<Contact?> GetById(long id);

        Task<IReadOnlyList<Contact>> GetByCompanyId(long companyId);

        Task<int> Update(Contact contact);

        Task<int> Delete(long id);

        Task<Contact?> GetByEmail(string email);

        Task<int> UpdateLastContactedOn(
            long id,
            DateTime lastContactedOn
        );
    }
}
