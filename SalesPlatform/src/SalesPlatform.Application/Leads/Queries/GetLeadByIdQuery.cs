using SalesPlatform.Application.Abstractions;

namespace SalesPlatform.Application.Leads.Queries
{
    public record GetLeadByIdQuery(long Id) : IQuery<Domain.Entities.Lead>;
}
