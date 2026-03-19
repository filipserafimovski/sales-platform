using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Products.DTOs;

namespace SalesPlatform.Application.Products.Queries
{
    public record GetAllProductsQuery() : IQuery<IReadOnlyList<ProductDto>>;
}
