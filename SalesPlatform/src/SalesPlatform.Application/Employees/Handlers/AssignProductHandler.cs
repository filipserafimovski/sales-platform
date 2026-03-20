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
        IEmployeeRepository employeeRepo,
        IProductRepository productRepo
    ) : ICommandHandler<AssignProductCommand>
    {
        public async Task Handle(AssignProductCommand command, CancellationToken cancellationToken)
        {
            EmployeeGuards.EnsureCanUpdate(currentUser);

            var product = await productRepo.GetById(command.ProductId, cancellationToken);
            if (product == null)
            {
                throw new NotFoundException($"Product with Id = {command.ProductId} not found");
            }

            var affectedRows = await employeeRepo.AssignProduct(
                command.EmployeeId,
                command.ProductId,
                cancellationToken
            );
            if (affectedRows <= 0)
            {
                throw new NotFoundException($"Employee with Id = {command.EmployeeId} not found");
            }

            logger.LogInformation(
                "Assigned product {ProductId} to employee {EmployeeId}",
                command.ProductId,
                command.EmployeeId
            );
        }
    }
}
