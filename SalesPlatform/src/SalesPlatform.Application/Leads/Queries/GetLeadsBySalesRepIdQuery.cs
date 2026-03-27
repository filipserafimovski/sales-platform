using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Leads.DTOs;

namespace SalesPlatform.Application.Leads.Queries
{
    public record GetLeadsBySalesRepIdQuery(long SalesRepId) : IQuery<IReadOnlyList<LeadDto>>;
}
