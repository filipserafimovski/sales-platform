using SalesPlatform.Application.Abstractions;

namespace SalesPlatform.Application.FollowUp.Queries
{
    public record GetFollowUpsByLeadIdQuery(long LeadId)
        : IQuery<IReadOnlyList<Domain.Entities.FollowUp>>;
}
