using SalesPlatform.Application.Contacts.DTOs;
using SalesPlatform.Domain.Entities;

namespace SalesPlatform.Application.Repositories
{
    public interface IContactRepository
    {
        Task<long> Create(Contact contact);

        Task<Contact?> GetById(long id);

        Task<ContactDto?> GetDtoById(long id);

        Task<IReadOnlyList<ContactDto>> GetByCompanyId(long companyId);

        Task<int> Update(Contact contact);

        Task<int> Delete(long id);

        Task<Contact?> GetByEmail(string email);

        Task<int> UpdateLastContactedOn(long id, DateTime lastContactedOn);
    }
}
