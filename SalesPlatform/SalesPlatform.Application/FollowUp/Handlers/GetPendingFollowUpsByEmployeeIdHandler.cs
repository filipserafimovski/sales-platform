using SalesPlatform.Domain.Repositories;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Exceptions;
using Entities = SalesPlatform.Domain.Entities;
using SalesPlatform.Application.FollowUp.Queries;

namespace SalesPlatform.Application.FollowUp.Handlers
{
    public class GetPendingFollowUpsByEmployeeIdHandler(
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
            
            return await followUpRepo.GetPendingByAssignedTo(query.EmployeeId);
        }
    }
}
