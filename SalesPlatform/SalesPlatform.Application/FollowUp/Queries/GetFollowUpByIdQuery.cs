using SalesPlatform.Application.Abstractions;

namespace SalesPlatform.Application.FollowUp.Queries
{
    public record GetFollowUpByIdQuery(long Id) : IQuery<Domain.Entities.FollowUp?>;
}
