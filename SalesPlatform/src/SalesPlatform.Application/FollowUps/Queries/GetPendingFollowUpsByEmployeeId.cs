using SalesPlatform.Application.Abstractions;

namespace SalesPlatform.Application.FollowUps.Queries
{
    public record GetPendingFollowUpsByEmployeeQuery(long EmployeeId)
        : IQuery<IReadOnlyList<Domain.Entities.FollowUp>>;
}
