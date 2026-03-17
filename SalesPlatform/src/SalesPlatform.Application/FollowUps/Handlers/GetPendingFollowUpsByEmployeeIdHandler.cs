using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Application.FollowUps.Queries;
using SalesPlatform.Application.Repositories;
using SalesPlatform.Domain.Entities;

namespace SalesPlatform.Application.FollowUps.Handlers
{
    public class GetPendingFollowUpsByEmployeeIdHandler(
        ILogger<GetPendingFollowUpsByEmployeeIdHandler> logger,
        ICurrentUser currentUser,
        IFollowUpRepository followUpRepo,
        IEmployeeRepository employeeRepo
    ) : IQueryHandler<GetPendingFollowUpsByEmployeeQuery, IReadOnlyList<FollowUp>>
    {
        public async Task<IReadOnlyList<FollowUp>> Handle(GetPendingFollowUpsByEmployeeQuery query)
        {
            var employee = await employeeRepo.GetById(query.EmployeeId);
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

            return await followUpRepo.GetPendingByAssignedTo(query.EmployeeId);
        }
    }
}
