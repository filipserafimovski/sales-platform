using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Products.DTOs;

namespace SalesPlatform.Application.Products.Queries
{
    public record GetAllProductsQuery() : IQuery<IReadOnlyList<ProductDto>>;
}
