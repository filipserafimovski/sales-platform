using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.FollowUps.DTOs;

namespace SalesPlatform.Application.FollowUps.Queries
{
    public record GetPendingFollowUpsByEmployeeQuery(long EmployeeId)
        : IQuery<IReadOnlyList<FollowUpDto>>;
}
