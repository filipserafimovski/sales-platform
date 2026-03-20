using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Application.FollowUps.DTOs;
using SalesPlatform.Application.FollowUps.Queries;
using SalesPlatform.Application.Repositories;

namespace SalesPlatform.Application.FollowUps.Handlers
{
    public class GetPendingFollowUpsByEmployeeIdHandler(
        ILogger<GetPendingFollowUpsByEmployeeIdHandler> logger,
        ICurrentUser currentUser,
        IFollowUpRepository followUpRepo,
        IEmployeeRepository employeeRepo
    ) : IQueryHandler<GetPendingFollowUpsByEmployeeQuery, IReadOnlyList<FollowUpDto>>
    {
        public async Task<IReadOnlyList<FollowUpDto>> Handle(
            GetPendingFollowUpsByEmployeeQuery query,
            CancellationToken cancellationToken
        )
        {
            var employee = await employeeRepo.GetById(query.EmployeeId, cancellationToken);
            if (employee == null)
            {
                throw new NotFoundException($"Employee with Id = {query.EmployeeId} not found");
            }

            FollowUpGuards.EnsureCanViewPendingFor(currentUser, query.EmployeeId);

            logger.LogInformation(
                "Employee {CurrentUserId} fetched all pending follow-ups for employee {EmployeeId}",
                currentUser.EmployeeId,
                query.EmployeeId
            );

            return await followUpRepo.GetPendingByAssignedTo(query.EmployeeId, cancellationToken);
        }
    }
}
