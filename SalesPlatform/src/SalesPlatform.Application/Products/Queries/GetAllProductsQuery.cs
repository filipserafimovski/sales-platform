using SalesPlatform.Application.Abstractions;

namespace SalesPlatform.Application.Products.Queries
{
    public record GetAllProductsQuery() : IQuery<IReadOnlyList<Domain.Entities.Product>>;
}
