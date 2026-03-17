using SalesPlatform.Application.Products.DTOs;
using SalesPlatform.Domain.Entities;

namespace SalesPlatform.Application.Repositories
{
    public interface IProductRepository
    {
        Task<long> Create(Product product);

        Task<ProductDto?> GetById(long id);

        Task<IReadOnlyList<ProductDto>> GetAll();

        Task<int> Update(Product product);

        Task<int> Delete(long id);
    }
}
