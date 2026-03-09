using SalesPlatform.Domain.Repositories;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Employee.Commands;
using SalesPlatform.Application.Exceptions;

namespace SalesPlatform.Application.Employee.Handlers
{
    public class DeactivateEmployeeHandler(
        ICurrentUser currentUser,
        IEmployeeRepository repo
    ) : ICommandHandler<DeactivateEmployeeCommand>
    {
        public async Task Handle(DeactivateEmployeeCommand command)
        {
            EmployeeGuards.EnsureCanDelete(currentUser);

            var affectedRows = await repo.Deactivate(command.Id);

            if (affectedRows <= 0)
            {
                throw new NotFoundException($"Employee with Id = {command.Id} not found");
            }
        }
    }
}
