using SalesPlatform.Application.Abstractions;

namespace SalesPlatform.Application.Order.Queries
{
    public record GetAllOrdersQuery() : IQuery<IReadOnlyList<Domain.Entities.Order>>;
}
