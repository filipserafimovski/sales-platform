using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions.Auth;
using SalesPlatform.Application.Abstractions.Caching;
using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.Common;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Application.Orders.Commands;

namespace SalesPlatform.Application.Orders.Handlers
{
    public class RestoreOrderHandler(
        ILogger<RestoreOrderHandler> logger,
        ICurrentUser currentUser,
        ICache cache,
        IRepository repository
    ) : ICommandHandler<RestoreOrderCommand>
    {
        public async Task Handle(RestoreOrderCommand command, CancellationToken cancellationToken)
        {
            OrderGuards.EnsureCanDelete(currentUser);

            var order =
                await repository.Orders.GetById(command.Id, cancellationToken, deletedOnly: true)
                ?? throw new NotFoundException($"Deleted order with Id = {command.Id} not found");

            var lead = await repository.Leads.GetById(order.LeadId, cancellationToken);
            if (lead is null)
            {
                throw new BusinessRuleException(
                    "Order cannot be restored while its lead is marked for deletion."
                );
            }

            var affectedRows = await repository.Orders.Restore(command.Id, cancellationToken);
            if (affectedRows <= 0)
            {
                throw new NotFoundException($"Deleted order with Id = {command.Id} not found");
            }

            await HandlerHelpers.InvalidateRevenueAnalytics(
                cache,
                repository,
                order,
                cancellationToken
            );

            logger.LogInformation(
                "Order {OrderId} restored by employee {EmployeeId}",
                command.Id,
                currentUser.EmployeeId
            );
        }
    }
}
