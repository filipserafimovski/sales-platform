using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions.Auth;
using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.Employees.Commands;
using SalesPlatform.Application.Exceptions;

namespace SalesPlatform.Application.Employees.Handlers
{
    public class AssignProductHandler(
        ILogger<AssignProductHandler> logger,
        ICurrentUser currentUser,
        IRepository repository
    ) : ICommandHandler<AssignProductCommand>
    {
        public async Task Handle(AssignProductCommand command, CancellationToken cancellationToken)
        {
            EmployeeGuards.EnsureCanUpdate(currentUser);

            var product = await repository.Products.GetById(command.ProductId, cancellationToken);
            if (product == null)
            {
                throw new NotFoundException($"Product with Id = {command.ProductId} not found");
            }

            var affectedRows = await repository.Employees.AssignProduct(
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
