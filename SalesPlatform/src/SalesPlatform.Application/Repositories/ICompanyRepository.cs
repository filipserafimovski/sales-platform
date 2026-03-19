using SalesPlatform.Domain.Entities;
using SalesPlatform.Domain.Enums;

namespace SalesPlatform.Application.Repositories;

public interface ICompanyRepository
{
    Task<IReadOnlyList<Company>> GetAll();

    Task<Company?> GetById(long id);

    Task<Company?> GetByNameAndIndustry(string name, CompanyIndustry industry);

    Task<long> Create(Company company);

    Task<int> Update(Company company);

    Task<int> Delete(long id);
}
