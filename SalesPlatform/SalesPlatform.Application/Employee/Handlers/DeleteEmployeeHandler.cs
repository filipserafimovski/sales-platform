using SalesPlatform.Domain.Repositories;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Employee.Commands;
using SalesPlatform.Application.Exceptions;

namespace SalesPlatform.Application.Employee.Handlers
{
    public class DeleteEmployeeHandler(
        ICurrentUser currentUser,
        IEmployeeRepository repo
    ) : ICommandHandler<DeleteEmployeeCommand>
    {
        public async Task Handle(DeleteEmployeeCommand command)
        {
            EmployeeGuards.EnsureCanDelete(currentUser);

            var affectedRows = await repo.Delete(command.Id);

            if (affectedRows <= 0)
            {
                throw new NotFoundException($"Employee with Id = {command.Id} not found");
            }
        }
    }
}
