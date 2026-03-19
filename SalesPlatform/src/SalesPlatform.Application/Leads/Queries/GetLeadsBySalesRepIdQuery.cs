using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Leads.DTOs;

namespace SalesPlatform.Application.Leads.Queries
{
    public record GetLeadsBySalesRepIdQuery(long SalesRepId) : IQuery<IReadOnlyList<LeadDto>>;
}
