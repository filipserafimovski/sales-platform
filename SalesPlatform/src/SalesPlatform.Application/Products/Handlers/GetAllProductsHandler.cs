using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Products.Queries;
using SalesPlatform.Domain.Entities;
using SalesPlatform.Domain.Repositories;

namespace SalesPlatform.Application.Products.Handlers
{
    public class GetAllProductsHandler(IProductRepository repo)
        : IQueryHandler<GetAllProductsQuery, IReadOnlyList<Product>>
    {
        public Task<IReadOnlyList<Product>> Handle(GetAllProductsQuery _)
        {
            return repo.GetAll();
        }
    }
}
