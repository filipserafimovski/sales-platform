using SalesPlatform.Application.Common.Pagination;
using SalesPlatform.Domain.Entities;
using SalesPlatform.Domain.Enums;

namespace SalesPlatform.Application.Abstractions.Repositories;

public interface ICompanyRepository
{
    Task<PagedResult<Company>> GetAll(
        int page,
        int pageSize,
        string? search,
        CancellationToken cancellationToken
    );

    Task<Company?> GetById(long id, CancellationToken cancellationToken);

    Task<Company?> GetByNameAndIndustry(
        string name,
        CompanyIndustry industry,
        string? customIndustryName,
        CancellationToken cancellationToken
    );

    Task<bool> ExistsSoftDeletedByNameAndIndustry(
        string name,
        CompanyIndustry industry,
        string? customIndustryName,
        CancellationToken cancellationToken
    );

    Task<long> Create(Company company, CancellationToken cancellationToken);

    Task<int> Update(Company company, CancellationToken cancellationToken);

    Task<int> SoftDelete(long id, CancellationToken cancellationToken);
}
