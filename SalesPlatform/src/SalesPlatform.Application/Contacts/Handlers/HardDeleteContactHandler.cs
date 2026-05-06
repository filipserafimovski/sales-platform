using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions.Auth;
using SalesPlatform.Application.Abstractions.Caching;
using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.Common;
using SalesPlatform.Application.Contacts.Commands;
using SalesPlatform.Application.Exceptions;

namespace SalesPlatform.Application.Contacts.Handlers
{
    public class HardDeleteContactHandler(
        ILogger<HardDeleteContactHandler> logger,
        ICurrentUser currentUser,
        ICache cache,
        IUnitOfWork unitOfWork,
        IRepository repository
    ) : ICommandHandler<HardDeleteContactCommand>
    {
        public async Task Handle(
            HardDeleteContactCommand command,
            CancellationToken cancellationToken
        )
        {
            ContactGuards.EnsureCanDelete(currentUser);

            await unitOfWork.BeginTransactionAsync(cancellationToken);
            try
            {
                var contact =
                    await repository.Contacts.GetById(
                        command.Id,
                        cancellationToken,
                        deletedOnly: true
                    )
                    ?? throw new NotFoundException(
                        $"Deleted contact with Id = {command.Id} not found"
                    );

                var deleteResult = await HandlerHelpers.HardDeleteContactGraph(
                    repository,
                    contact.Id,
                    cancellationToken
                );

                await unitOfWork.CommitAsync(cancellationToken);

                await HandlerHelpers.InvalidateAffectedCaches(
                    cache,
                    repository,
                    deleteResult.NoCallListEntries,
                    cancellationToken
                );

                logger.LogInformation(
                    "Contact {ContactId} hard deleted by employee {EmployeeId}. Leads={LeadCount}, FollowUps={FollowUpCount}, Orders={OrderCount}, OrderItems={OrderItemCount}, NoCallListEntries={NoCallListEntryCount}",
                    command.Id,
                    currentUser.EmployeeId,
                    deleteResult.Leads,
                    deleteResult.FollowUps,
                    deleteResult.Orders,
                    deleteResult.OrderItems,
                    deleteResult.NoCallListEntries
                );
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "HardDeleteContact {ContactId} unsuccessful", command.Id);

                await unitOfWork.RollbackAsync();

                throw;
            }
        }
    }
}
