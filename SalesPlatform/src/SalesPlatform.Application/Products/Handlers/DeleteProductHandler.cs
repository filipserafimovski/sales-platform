using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Application.Products.Commands;
using SalesPlatform.Application.Repositories;

namespace SalesPlatform.Application.Products.Handlers
{
    public class DeleteProductHandler(
        ILogger<DeleteProductHandler> logger,
        ICurrentUser currentUser,
        IRepository repository
    ) : ICommandHandler<DeleteProductCommand>
    {
        public async Task Handle(DeleteProductCommand command, CancellationToken cancellationToken)
        {
            ProductGuards.EnsureCanDelete(currentUser);

            var affectedRows = await repository.Products.Delete(command.Id, cancellationToken);
            if (affectedRows <= 0)
            {
                throw new NotFoundException($"Product with Id = {command.Id} not found");
            }

            logger.LogInformation(
                "Employee {EmployeeId} deleted product {ProductId}",
                currentUser.EmployeeId,
                command.Id
            );
        }
    }
}
