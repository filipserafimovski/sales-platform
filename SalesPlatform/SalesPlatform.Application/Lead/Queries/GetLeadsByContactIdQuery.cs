using SalesPlatform.Application.Abstractions;

namespace SalesPlatform.Application.Lead.Queries
{
    public record GetLeadsByContactIdQuery(long ContactId)
        : IQuery<IReadOnlyList<Domain.Entities.Lead>>;
}
