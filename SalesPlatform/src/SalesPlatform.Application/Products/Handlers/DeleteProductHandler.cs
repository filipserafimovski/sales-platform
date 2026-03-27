using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions.Auth;
using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Application.Products.Commands;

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
