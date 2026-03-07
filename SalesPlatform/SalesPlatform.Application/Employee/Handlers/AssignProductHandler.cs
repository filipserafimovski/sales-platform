using SalesPlatform.Domain.Repositories;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Employee.Commands;
using SalesPlatform.Application.Exceptions;

namespace SalesPlatform.Application.Employee.Handlers
{
    public class AssignProductHandler(
        ICurrentUser currentUser,
        IEmployeeRepository repo
    ) : ICommandHandler<AssignProductCommand>
    {
        public async Task Handle(AssignProductCommand command)
        {
            EmployeeGuards.EnsureCanUpdate(currentUser);

            var affectedRows = await repo.AssignProduct(command.SalesRepId, command.ProductId);

            if (affectedRows <= 0)
            {
                throw new NotFoundException($"Employee with Id = {command.SalesRepId} not found");
            }
        }
    }
}