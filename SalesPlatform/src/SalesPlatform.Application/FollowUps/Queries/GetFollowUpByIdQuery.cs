using SalesPlatform.Application.Abstractions;

namespace SalesPlatform.Application.FollowUps.Queries
{
    public record GetFollowUpByIdQuery(long Id) : IQuery<Domain.Entities.FollowUp>;
}
