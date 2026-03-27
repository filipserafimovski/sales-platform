using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.FollowUps.DTOs;

namespace SalesPlatform.Application.FollowUps.Queries
{
    public record GetPendingFollowUpsByEmployeeQuery(long EmployeeId)
        : IQuery<IReadOnlyList<FollowUpDto>>;
}
