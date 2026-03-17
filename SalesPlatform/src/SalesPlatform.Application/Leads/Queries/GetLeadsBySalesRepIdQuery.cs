using SalesPlatform.Application.Abstractions;

namespace SalesPlatform.Application.Leads.Queries
{
    public record GetLeadsBySalesRepIdQuery(long SalesRepId)
        : IQuery<IReadOnlyList<Domain.Entities.Lead>>;
}
