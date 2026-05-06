using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions.Auth;
using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.Common;
using SalesPlatform.Application.Contacts.Commands;

namespace SalesPlatform.Application.Contacts.Handlers
{
    public class SoftDeleteContactHandler(
        ILogger<SoftDeleteContactHandler> logger,
        ICurrentUser currentUser,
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

                logger.LogInformation(
                    "Contact {ContactId} deleted by employee {EmployeeId}. Leads={LeadCount}, FollowUps={FollowUpCount}, Orders={OrderCount}",
                    command.Id,
                    currentUser.EmployeeId,
                    deleteResult.Leads,
                    deleteResult.FollowUps,
                    deleteResult.Orders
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
