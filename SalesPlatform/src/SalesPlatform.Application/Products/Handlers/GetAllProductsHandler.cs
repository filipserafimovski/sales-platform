using SalesPlatform.Application.Abstractions.Caching;
using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.Common.Caching;
using SalesPlatform.Application.Products.DTOs;
using SalesPlatform.Application.Products.Queries;

namespace SalesPlatform.Application.Products.Handlers
{
    public class GetAllProductsHandler(IRepository repository, ICache cache)
        : IQueryHandler<GetAllProductsQuery, IReadOnlyList<ProductDto>>
    {
        public async Task<IReadOnlyList<ProductDto>> Handle(
            GetAllProductsQuery _,
            CancellationToken cancellationToken
        )
        {
            return await cache.GetOrSetAsync(
                CacheKeys.Products.GetAll(),
                async () =>
                {
                    var products = await repository.Products.GetAll(cancellationToken);
                    return products.Select(p => p.ToDto()).ToList();
                },
                TimeSpan.FromDays(30),
                cancellationToken
            );
        }
    }
}
