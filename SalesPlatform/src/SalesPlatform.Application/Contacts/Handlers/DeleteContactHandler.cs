using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions.Auth;
using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.Common;
using SalesPlatform.Application.Contacts.Commands;
using SalesPlatform.Application.Exceptions;

namespace SalesPlatform.Application.Contacts.Handlers
{
    public class DeleteContactHandler(
        ILogger<DeleteContactHandler> logger,
        ICurrentUser currentUser,
        IUnitOfWork unitOfWork,
        IRepository repository
    ) : ICommandHandler<DeleteContactCommand>
    {
        public async Task Handle(DeleteContactCommand command, CancellationToken cancellationToken)
        {
            ContactGuards.EnsureCanDelete(currentUser);

            await unitOfWork.BeginTransactionAsync(cancellationToken);
            try
            {
                var leadIds = await repository.Leads.GetIdsByContactId(
                    command.Id,
                    cancellationToken
                );

                var affectedRows = await repository.Contacts.Delete(command.Id, cancellationToken);
                if (affectedRows <= 0)
                {
                    throw new NotFoundException($"Contact with Id = {command.Id} not found");
                }

                var deletedFollowUps = 0;
                var deletedOrders = 0;
                foreach (var leadId in leadIds)
                {
                    var leadRows = await repository.Leads.Delete(leadId, cancellationToken);
                    if (leadRows <= 0)
                    {
                        throw new NotFoundException($"Lead with Id = {leadId} not found");
                    }

                    var deleteResult = await HandlerHelpers.DeleteLeadGraph(
                        repository,
                        leadId,
                        cancellationToken
                    );
                    deletedFollowUps += deleteResult.FollowUps;
                    deletedOrders += deleteResult.Orders;
                }

                await unitOfWork.CommitAsync(cancellationToken);

                logger.LogInformation(
                    "Contact {ContactId} deleted by employee {EmployeeId}. Leads={LeadCount}, FollowUps={FollowUpCount}, Orders={OrderCount}",
                    command.Id,
                    currentUser.EmployeeId,
                    leadIds.Count,
                    deletedFollowUps,
                    deletedOrders
                );
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "DeleteContact {ContactId} unsuccessful", command.Id);

                await unitOfWork.RollbackAsync();

                throw;
            }
        }
    }
}
