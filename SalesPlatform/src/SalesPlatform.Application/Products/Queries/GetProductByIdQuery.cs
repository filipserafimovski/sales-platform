using SalesPlatform.Application.Abstractions;

namespace SalesPlatform.Application.Products.Queries
{
    public record GetProductByIdQuery(long Id) : IQuery<Domain.Entities.Product>;
}
