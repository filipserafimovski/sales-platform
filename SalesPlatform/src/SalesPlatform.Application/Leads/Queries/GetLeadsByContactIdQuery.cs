using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Leads.DTOs;

namespace SalesPlatform.Application.Leads.Queries
{
    public record GetLeadsByContactIdQuery(long ContactId) : IQuery<IReadOnlyList<LeadDto>>;
}
