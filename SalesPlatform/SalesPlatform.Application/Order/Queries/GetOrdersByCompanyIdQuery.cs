using SalesPlatform.Application.Abstractions;

namespace SalesPlatform.Application.Order.Queries
{
    public record GetOrdersByCompanyIdQuery(long CompanyId)
        : IQuery<IReadOnlyList<Domain.Entities.Order>>;
}
