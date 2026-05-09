using SalesPlatform.Application.Common.Pagination;
using SalesPlatform.Application.Common.Sorting;
using SalesPlatform.Domain.Entities;

namespace SalesPlatform.Application.Abstractions.Repositories
{
    public interface IProductRepository
    {
        Task<long> Create(Product product, CancellationToken cancellationToken);

        Task<Product?> GetById(
            long id,
            CancellationToken cancellationToken,
            bool deletedOnly = false
        );

        Task<PagedResult<Product>> GetAll(
            int page,
            int pageSize,
            CancellationToken cancellationToken,
            bool deletedOnly = false,
            string? search = null,
            string? sortBy = null,
            SortDirection sortDirection = SortDirection.Desc
        );

        Task<int> Update(Product product, CancellationToken cancellationToken);

        Task<int> SoftDelete(long id, CancellationToken cancellationToken);

        Task<int> Restore(long id, CancellationToken cancellationToken);

        Task<int> HardDelete(long id, CancellationToken cancellationToken);
    }
}
