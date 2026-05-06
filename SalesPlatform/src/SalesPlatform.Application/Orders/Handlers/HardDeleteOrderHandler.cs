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
    public class HardDeleteOrderHandler(
        ILogger<HardDeleteOrderHandler> logger,
        ICurrentUser currentUser,
        ICache cache,
        IUnitOfWork unitOfWork,
        IRepository repository
    ) : ICommandHandler<HardDeleteOrderCommand>
    {
        public async Task Handle(
            HardDeleteOrderCommand command,
            CancellationToken cancellationToken
        )
        {
            OrderGuards.EnsureCanDelete(currentUser);

            await unitOfWork.BeginTransactionAsync(cancellationToken);
            try
            {
                var order =
                    await repository.Orders.GetById(
                        command.Id,
                        cancellationToken,
                        deletedOnly: true
                    )
                    ?? throw new NotFoundException(
                        $"Deleted order with Id = {command.Id} not found"
                    );

                await HandlerHelpers.HardDeleteOrderGraph(repository, order.Id, cancellationToken);

                await unitOfWork.CommitAsync(cancellationToken);

                await HandlerHelpers.InvalidateRevenueAnalytics(
                    cache,
                    repository,
                    order,
                    cancellationToken
                );

                logger.LogInformation(
                    "Order {OrderId} hard deleted by employee {EmployeeId}",
                    command.Id,
                    currentUser.EmployeeId
                );
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "HardDeleteOrder {OrderId} unsuccessful", command.Id);

                await unitOfWork.RollbackAsync();

                throw;
            }
        }
    }
}
