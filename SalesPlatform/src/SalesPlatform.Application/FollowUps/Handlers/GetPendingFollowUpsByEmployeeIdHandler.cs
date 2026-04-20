using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions.Auth;
using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.Common.Pagination;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Application.FollowUps.DTOs;
using SalesPlatform.Application.FollowUps.Queries;
using SalesPlatform.Domain.Enums;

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
            var employee = await repository.Employees.GetById(query.EmployeeId, cancellationToken);
            if (employee == null)
            {
                throw new NotFoundException($"Employee with Id = {query.EmployeeId} not found");
            }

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
                "Employee {CurrentUserId} fetched all pending follow-ups for employee {EmployeeId}",
                currentUser.EmployeeId,
                query.EmployeeId
            );

            var followUps = await repository.FollowUps.GetPendingByAssignedTo(
                query.EmployeeId,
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
