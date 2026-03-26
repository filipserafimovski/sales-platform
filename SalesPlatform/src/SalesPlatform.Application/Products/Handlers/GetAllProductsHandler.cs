using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Products.DTOs;
using SalesPlatform.Application.Products.Queries;
using SalesPlatform.Application.Repositories;

namespace SalesPlatform.Application.Products.Handlers
{
    public class GetAllProductsHandler(IRepository repository)
        : IQueryHandler<GetAllProductsQuery, IReadOnlyList<ProductDto>>
    {
        public async Task<IReadOnlyList<ProductDto>> Handle(
            GetAllProductsQuery _,
            CancellationToken cancellationToken
        )
        {
            var products = await repository.Products.GetAll(cancellationToken);
            return products.Select(p => p.ToDto()).ToList();
        }
    }
}
