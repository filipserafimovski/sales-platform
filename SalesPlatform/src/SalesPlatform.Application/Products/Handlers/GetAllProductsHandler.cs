using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Products.DTOs;
using SalesPlatform.Application.Products.Queries;
using SalesPlatform.Application.Repositories;

namespace SalesPlatform.Application.Products.Handlers
{
    public class GetAllProductsHandler(IProductRepository repo)
        : IQueryHandler<GetAllProductsQuery, IReadOnlyList<ProductDto>>
    {
        public Task<IReadOnlyList<ProductDto>> Handle(GetAllProductsQuery _)
        {
            return repo.GetAll();
        }
    }
}
