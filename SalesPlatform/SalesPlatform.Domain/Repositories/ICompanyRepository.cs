using SalesPlatform.Domain.Enums;
using SalesPlatform.Domain.Entities;

namespace SalesPlatform.Domain.Repositories;

public interface ICompanyRepository
{
    Task<IReadOnlyList<Company>> GetAll();

    Task<Company?> GetById(long id);

    Task<Company?> GetByNameAndIndustry(
        string name,
        CompanyIndustry industry
    );

    Task<long> Create(Company company);

    Task<int> Update(Company company);

    Task<int> Delete(long id);
}
