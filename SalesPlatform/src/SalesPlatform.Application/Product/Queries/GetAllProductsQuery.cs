using SalesPlatform.Application.Abstractions;

namespace SalesPlatform.Application.Product.Queries
{
    public record GetAllProductsQuery() : IQuery<IReadOnlyList<Domain.Entities.Product>>;
}
