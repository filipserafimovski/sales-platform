using SalesPlatform.Domain.Repositories;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Employee.Commands;
using SalesPlatform.Application.Exceptions;

namespace SalesPlatform.Application.Employee.Handlers
{
    public class AssignManagerHandler(
        ICurrentUser currentUser,
        IEmployeeRepository repo
    ) : ICommandHandler<AssignManagerCommand>
    {
        public async Task Handle(AssignManagerCommand command)
        {
            EmployeeGuards.EnsureCanUpdate(currentUser);

            var affectedRows = await repo.AssignManager(command.EmployeeId, command.ManagerId);

            if (affectedRows <= 0)
            {
                throw new NotFoundException($"Employee with Id = {command.EmployeeId} not found");
            }
        }
    }
}