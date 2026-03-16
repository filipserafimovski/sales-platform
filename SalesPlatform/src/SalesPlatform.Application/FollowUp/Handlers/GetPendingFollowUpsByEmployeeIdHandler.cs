using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Application.FollowUp.Queries;
using SalesPlatform.Domain.Repositories;
using Entities = SalesPlatform.Domain.Entities;

namespace SalesPlatform.Application.FollowUp.Handlers
{
    public class GetPendingFollowUpsByEmployeeIdHandler(
        ILogger<GetPendingFollowUpsByEmployeeIdHandler> logger,
        ICurrentUser currentUser,
        IFollowUpRepository followUpRepo,
        IEmployeeRepository employeeRepo
    ) : IQueryHandler<GetPendingFollowUpsByEmployeeQuery, IReadOnlyList<Entities.FollowUp>>
    {
        public async Task<IReadOnlyList<Entities.FollowUp>> Handle(
            GetPendingFollowUpsByEmployeeQuery query
        )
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
