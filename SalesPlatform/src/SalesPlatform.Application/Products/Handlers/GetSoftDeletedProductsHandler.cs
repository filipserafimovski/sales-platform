using SalesPlatform.Application.Abstractions.Auth;
using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.Common.Pagination;
using SalesPlatform.Application.Products.DTOs;
using SalesPlatform.Application.Products.Queries;

namespace SalesPlatform.Application.Products.Handlers
{
    public class GetSoftDeletedProductsHandler(ICurrentUser currentUser, IRepository repository)
        : IQueryHandler<GetSoftDeletedProductsQuery, PagedResult<ProductDto>>
    {
        public async Task<PagedResult<ProductDto>> Handle(
            GetSoftDeletedProductsQuery query,
            CancellationToken cancellationToken
        )
        {
            ProductGuards.EnsureCanDelete(currentUser);

            var products = await repository.Products.GetAll(
                query.Page,
                query.PageSize,
                cancellationToken,
                deletedOnly: true,
                search: query.Search,
                sortBy: query.SortBy,
                sortDirection: query.SortDirection
            );

            return new PagedResult<ProductDto>(
                products.Items.Select(p => p.ToDto()).ToList(),
                products.Page,
                products.PageSize,
                products.TotalCount
            );
        }
    }
}
