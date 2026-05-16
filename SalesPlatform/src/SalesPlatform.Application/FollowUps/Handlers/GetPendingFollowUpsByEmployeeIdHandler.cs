using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions.Auth;
using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.Common;
using SalesPlatform.Application.Common.Pagination;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Application.FollowUps.DTOs;
using SalesPlatform.Application.FollowUps.Queries;

namespace SalesPlatform.Application.FollowUps.Handlers
{
    public class GetPendingFollowUpsByEmployeeIdHandler(
        ILogger<GetPendingFollowUpsByEmployeeIdHandler> logger,
        ICurrentUser currentUser,
        IRepository repository
    ) : IQueryHandler<GetPendingFollowUpsByEmployeeQuery, PagedResult<FollowUpDto>>
    {
        public async Task<PagedResult<FollowUpDto>> Handle(
            GetPendingFollowUpsByEmployeeQuery query,
            CancellationToken cancellationToken
        )
        {
            var timestamp = DateTime.UtcNow;
            var timeZone = TimeZoneHelpers.Resolve(query.TimeZone);
            var (beginningOfToday, beginningOfTomorrow) = TimeZoneHelpers.GetUtcDayRange(
                timestamp,
                timeZone
            );

            var employee = await repository.Employees.GetById(query.EmployeeId, cancellationToken);
            if (employee == null)
            {
                throw new NotFoundException($"Employee with Id = {query.EmployeeId} not found");
            }

            await FollowUpGuards.EnsureCanViewPendingFor(
                currentUser,
                query.EmployeeId,
                repository.Employees.IsManagedBy,
                cancellationToken
            );

            logger.LogInformation(
                "Employee {CurrentUserId} fetched pending follow-ups for employee {EmployeeId} page {Page} with page size {PageSize}",
                currentUser.EmployeeId,
                query.EmployeeId,
                query.Page,
                query.PageSize
            );

            var followUps = await repository.FollowUps.GetPendingByAssignedTo(
                query.EmployeeId,
                query.Page,
                query.PageSize,
                query.ExcludeDueToday ? beginningOfToday : null,
                query.ExcludeDueToday ? beginningOfTomorrow : null,
                cancellationToken
            );

            foreach (var followUp in followUps.Items)
            {
                followUp.IsOverdue = followUp.DueAt < timestamp;
            }

            return followUps;
        }
    }
}
