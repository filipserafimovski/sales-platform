using SalesPlatform.Domain.Entities;

namespace SalesPlatform.Application.Repositories
{
    public interface IProductRepository
    {
        Task<long> Create(Product product);

        Task<Product?> GetById(long id);

        Task<IReadOnlyList<Product>> GetAll();

        Task<int> Update(Product product);

        Task<int> Delete(long id);
    }
}
