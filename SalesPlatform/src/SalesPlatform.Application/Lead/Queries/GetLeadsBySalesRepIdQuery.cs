using SalesPlatform.Application.Abstractions;

namespace SalesPlatform.Application.Lead.Queries
{
    public record GetLeadsBySalesRepIdQuery(long SalesRepId)
        : IQuery<IReadOnlyList<Domain.Entities.Lead>>;
}
