using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Employees.Commands;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Application.Repositories;

namespace SalesPlatform.Application.Employees.Handlers
{
    public class AssignProductHandler(
        ILogger<AssignProductHandler> logger,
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

            logger.LogInformation(
                "Assigned product {ProductId} to employee {EmployeeId}",
                command.ProductId,
                command.SalesRepId
            );
        }
    }
}
