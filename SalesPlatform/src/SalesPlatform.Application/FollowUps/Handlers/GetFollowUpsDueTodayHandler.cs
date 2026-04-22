using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions.Auth;
using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.Common.Pagination;
using SalesPlatform.Application.FollowUps.DTOs;
using SalesPlatform.Application.FollowUps.Queries;
using SalesPlatform.Domain.Enums;

namespace SalesPlatform.Application.FollowUps.Handlers
{
    public class GetFollowUpsDueTodayHandler(
        ILogger<GetFollowUpsDueTodayHandler> logger,
        ICurrentUser currentUser,
        IRepository repository
    ) : IQueryHandler<GetFollowUpsDueTodayQuery, PagedResult<FollowUpDto>>
    {
        public async Task<PagedResult<FollowUpDto>> Handle(
            GetFollowUpsDueTodayQuery query,
            CancellationToken cancellationToken
        )
        {
            var timestamp = query.Timestamp;
            var beginningOfToday = timestamp.Date;
            var beginningOfTomorrow = beginningOfToday.AddDays(1);
            var employeeId = query.EmployeeId;

            if (
                currentUser.Role != EmployeeRole.SalesManager
                || !await repository.Employees.IsManagedBy(
                    query.EmployeeId,
                    currentUser.EmployeeId,
                    cancellationToken
                )
            )
            {
                FollowUpGuards.EnsureCanViewPendingFor(currentUser, query.EmployeeId);
            }

            logger.LogInformation(
                "{CurrentUserId} fetched follow-ups due {Date} for employee {EmployeeId} page {Page} with page size {PageSize}",
                currentUser.EmployeeId,
                beginningOfToday,
                employeeId,
                query.Page,
                query.PageSize
            );

            var followUps = await repository.FollowUps.GetDueBetweenForEmployee(
                employeeId,
                beginningOfToday,
                beginningOfTomorrow,
                query.Page,
                query.PageSize,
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
