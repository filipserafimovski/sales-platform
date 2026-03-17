using SalesPlatform.Application.Abstractions;

namespace SalesPlatform.Application.Leads.Queries
{
    public record GetLeadsByContactIdQuery(long ContactId)
        : IQuery<IReadOnlyList<Domain.Entities.Lead>>;
}
