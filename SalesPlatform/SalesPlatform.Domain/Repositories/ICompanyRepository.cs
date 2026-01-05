using SalesPlatform.Domain.Entities;

namespace SalesPlatform.Domain.Repositories;

public interface ICompanyRepository
{
    Task<IReadOnlyList<Company>> GetAll();

    Task<Company?> GetById(long id);

    Task<long> Create(Company company);

    Task Update(Company company);

    Task Delete(long id);
}
