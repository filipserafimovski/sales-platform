using SalesPlatform.Application.Abstractions;

namespace SalesPlatform.Application.Orders.Queries
{
    public record GetOrdersByCompanyIdQuery(long CompanyId)
        : IQuery<IReadOnlyList<Domain.Entities.Order>>;
}
