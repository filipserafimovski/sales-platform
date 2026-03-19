using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.FollowUps.DTOs;

namespace SalesPlatform.Application.FollowUps.Queries
{
    public record GetFollowUpsByLeadIdQuery(long LeadId) : IQuery<IReadOnlyList<FollowUpDto>>;
}
