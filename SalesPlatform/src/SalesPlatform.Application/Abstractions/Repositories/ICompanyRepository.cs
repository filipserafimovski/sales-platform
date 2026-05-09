using SalesPlatform.Application.Common.Pagination;
using SalesPlatform.Application.Common.Sorting;
using SalesPlatform.Domain.Entities;
using SalesPlatform.Domain.Enums;

namespace SalesPlatform.Application.Abstractions.Repositories;

public interface ICompanyRepository
{
    Task<PagedResult<Company>> GetAll(
        int page,
        int pageSize,
        string? search,
        CancellationToken cancellationToken,
        bool deletedOnly = false,
        string? sortBy = null,
        SortDirection sortDirection = SortDirection.Desc
    );

    Task<Company?> GetById(long id, CancellationToken cancellationToken, bool deletedOnly = false);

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

    Task<int> Restore(long id, CancellationToken cancellationToken);

    Task<int> HardDelete(long id, CancellationToken cancellationToken);
}
