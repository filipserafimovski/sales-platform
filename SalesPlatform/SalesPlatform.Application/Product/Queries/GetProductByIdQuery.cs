using SalesPlatform.Application.Abstractions;

namespace SalesPlatform.Application.Product.Queries
{
    public record GetProductByIdQuery(long Id) : IQuery<Domain.Entities.Product?>;
}
