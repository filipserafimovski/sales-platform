using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions.Auth;
using SalesPlatform.Application.Abstractions.Caching;
using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.Common;
using SalesPlatform.Application.Common.Caching;
using SalesPlatform.Application.Contacts.Commands;

namespace SalesPlatform.Application.Contacts.Handlers
{
    public class SoftDeleteContactHandler(
        ILogger<SoftDeleteContactHandler> logger,
        ICurrentUser currentUser,
        ICache cache,
        IUnitOfWork unitOfWork,
        IRepository repository
    ) : ICommandHandler<SoftDeleteContactCommand>
    {
        public async Task Handle(
            SoftDeleteContactCommand command,
            CancellationToken cancellationToken
        )
        {
            ContactGuards.EnsureCanDelete(currentUser);

            await unitOfWork.BeginTransactionAsync(cancellationToken);
            try
            {
                var deleteResult = await HandlerHelpers.SoftDeleteContactGraph(
                    repository,
                    command.Id,
                    cancellationToken
                );

                await unitOfWork.CommitAsync(cancellationToken);
                if (deleteResult.NoCallListEntries > 0)
                {
                    await cache.RemoveByPrefixAsync(CacheKeys.NoCallList, cancellationToken);
                }

                logger.LogInformation(
                    "Contact {ContactId} deleted by employee {EmployeeId}. Leads={LeadCount}, FollowUps={FollowUpCount}, Orders={OrderCount}, NoCallListEntries={NoCallListEntryCount}",
                    command.Id,
                    currentUser.EmployeeId,
                    deleteResult.Leads,
                    deleteResult.FollowUps,
                    deleteResult.Orders,
                    deleteResult.NoCallListEntries
                );
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "SoftDeleteContact {ContactId} unsuccessful", command.Id);

                await unitOfWork.RollbackAsync();

                throw;
            }
        }
    }
}
