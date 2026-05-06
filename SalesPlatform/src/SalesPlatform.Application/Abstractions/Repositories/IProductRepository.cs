using SalesPlatform.Application.Common.Pagination;
using SalesPlatform.Domain.Entities;

namespace SalesPlatform.Application.Abstractions.Repositories
{
    public interface IProductRepository
    {
        Task<long> Create(Product product, CancellationToken cancellationToken);

        Task<Product?> GetById(long id, CancellationToken cancellationToken);

        Task<PagedResult<Product>> GetAll(
            int page,
            int pageSize,
            CancellationToken cancellationToken
        );

        Task<int> Update(Product product, CancellationToken cancellationToken);

        Task<int> SoftDelete(long id, CancellationToken cancellationToken);
    }
}
