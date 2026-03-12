using SalesPlatform.Application.Abstractions;

namespace SalesPlatform.Application.FollowUp.Queries
{
    public record GetPendingFollowUpsByEmployeeQuery(long EmployeeId)
        : IQuery<IReadOnlyList<Domain.Entities.FollowUp>>;
}
