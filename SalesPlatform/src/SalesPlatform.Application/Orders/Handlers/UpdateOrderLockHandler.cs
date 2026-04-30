using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions.Auth;
using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Application.Orders.Commands;

namespace SalesPlatform.Application.Orders.Handlers
{
    public class UpdateOrderLockHandler(
        ILogger<UpdateOrderLockHandler> logger,
        ICurrentUser currentUser,
        IRepository repository
    ) : ICommandHandler<UpdateOrderLockCommand>
    {
        public async Task Handle(
            UpdateOrderLockCommand command,
            CancellationToken cancellationToken
        )
        {
            var order =
                await repository.Orders.GetById(command.Id, cancellationToken)
                ?? throw new NotFoundException($"Order with Id = {command.Id} was not found");

            OrderGuards.EnsureCanToggleLock(currentUser, order);

            var affectedRows = await repository.Orders.UpdateLockState(
                command.Id,
                command.IsLocked,
                cancellationToken
            );
            if (affectedRows <= 0)
            {
                throw new NotFoundException($"Order with Id = {command.Id} was not found");
            }

            logger.LogInformation(
                "Employee {EmployeeId} set Order {OrderId} lock state to {IsLocked}",
                currentUser.EmployeeId,
                command.Id,
                command.IsLocked
            );
        }
    }
}
