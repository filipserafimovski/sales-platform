using SalesPlatform.Application.Abstractions.Caching;
using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.Common.Caching;
using SalesPlatform.Application.Common.Pagination;
using SalesPlatform.Application.Products.DTOs;
using SalesPlatform.Application.Products.Queries;

namespace SalesPlatform.Application.Products.Handlers
{
    public class GetAllProductsHandler(IRepository repository, ICache cache)
        : IQueryHandler<GetAllProductsQuery, PagedResult<ProductDto>>
    {
        public async Task<PagedResult<ProductDto>> Handle(
            GetAllProductsQuery query,
            CancellationToken cancellationToken
        )
        {
            return await cache.GetOrSetAsync(
                $"{CacheKeys.Products.GetAll()}:p:{query.Page}:s:{query.PageSize}",
                async () =>
                {
                    var products = await repository.Products.GetAll(
                        query.Page,
                        query.PageSize,
                        cancellationToken,
                        deletedOnly: false
                    );
                    return new PagedResult<ProductDto>(
                        products.Items.Select(p => p.ToDto()).ToList(),
                        products.Page,
                        products.PageSize,
                        products.TotalCount
                    );
                },
                TimeSpan.FromDays(30),
                cancellationToken
            );
        }
    }
}
