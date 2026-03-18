using SalesPlatform.Application.Contacts.DTOs;
using SalesPlatform.Domain.Entities;

namespace SalesPlatform.Application.Repositories
{
    public interface IContactRepository
    {
        Task<long> Create(Contact contact);

        Task<ContactDto?> GetById(long id);

        Task<IReadOnlyList<ContactDto>> GetByCompanyId(long companyId);

        Task<int> Update(Contact contact);

        Task<int> Delete(long id);

        Task<ContactDto?> GetByEmail(string email);

        Task<int> UpdateLastContactedOn(long id, DateTime lastContactedOn);
    }
}
