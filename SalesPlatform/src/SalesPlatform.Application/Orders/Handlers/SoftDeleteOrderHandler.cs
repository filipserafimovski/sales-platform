using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions.Auth;
using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Application.Orders.Commands;

namespace SalesPlatform.Application.Orders.Handlers
{
    public class SoftDeleteOrderHandler(
        ILogger<SoftDeleteOrderHandler> logger,
        ICurrentUser currentUser,
        IRepository repository
    ) : ICommandHandler<SoftDeleteOrderCommand>
    {
        public async Task Handle(
            SoftDeleteOrderCommand command,
            CancellationToken cancellationToken
        )
        {
            OrderGuards.EnsureCanDelete(currentUser);

            var affectedRows = await repository.Orders.SoftDelete(command.Id, cancellationToken);
            if (affectedRows <= 0)
            {
                throw new NotFoundException($"Order with Id = {command.Id} was not found");
            }

            logger.LogInformation(
                "Employee {EmployeeId} successfully deleted order {OrderId}",
                currentUser.EmployeeId,
                command.Id
            );
        }
    }
}
