using SalesPlatform.Domain.Entities;

namespace SalesPlatform.Application.Abstractions.Repositories
{
    public interface IProductRepository
    {
        Task<long> Create(Product product, CancellationToken cancellationToken);

        Task<Product?> GetById(long id, CancellationToken cancellationToken);

        Task<IReadOnlyList<Product>> GetAll(CancellationToken cancellationToken);

        Task<int> Update(Product product, CancellationToken cancellationToken);

        Task<int> Delete(long id, CancellationToken cancellationToken);
    }
}
