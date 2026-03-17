using SalesPlatform.Application.Abstractions;

namespace SalesPlatform.Application.FollowUps.Queries
{
    public record GetFollowUpsByLeadIdQuery(long LeadId)
        : IQuery<IReadOnlyList<Domain.Entities.FollowUp>>;
}
