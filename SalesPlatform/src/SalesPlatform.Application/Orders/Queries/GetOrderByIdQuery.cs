using SalesPlatform.Application.Abstractions;

namespace SalesPlatform.Application.Orders.Queries
{
    public record GetOrderByIdQuery(long Id) : IQuery<Domain.Entities.Order>;
}
