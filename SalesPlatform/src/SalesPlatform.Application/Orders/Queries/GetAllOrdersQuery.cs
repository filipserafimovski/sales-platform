using SalesPlatform.Application.Abstractions;

namespace SalesPlatform.Application.Orders.Queries
{
    public record GetAllOrdersQuery() : IQuery<IReadOnlyList<Domain.Entities.Order>>;
}
