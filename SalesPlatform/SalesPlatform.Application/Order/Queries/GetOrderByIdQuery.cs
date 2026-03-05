using SalesPlatform.Application.Abstractions;

namespace SalesPlatform.Application.Order.Queries
{
    public record GetOrderByIdQuery(long Id) : IQuery<Domain.Entities.Order?>;
}
