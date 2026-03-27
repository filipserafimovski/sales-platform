using SalesPlatform.Domain.Entities;
using SalesPlatform.Domain.Enums;

namespace SalesPlatform.Application.Abstractions.Repositories;

public interface ICompanyRepository
{
    Task<IReadOnlyList<Company>> GetAll(CancellationToken cancellationToken);

    Task<Company?> GetById(long id, CancellationToken cancellationToken);

    Task<Company?> GetByNameAndIndustry(
        string name,
        CompanyIndustry industry,
        CancellationToken cancellationToken
    );

    Task<long> Create(Company company, CancellationToken cancellationToken);

    Task<int> Update(Company company, CancellationToken cancellationToken);

    Task<int> Delete(long id, CancellationToken cancellationToken);
}
