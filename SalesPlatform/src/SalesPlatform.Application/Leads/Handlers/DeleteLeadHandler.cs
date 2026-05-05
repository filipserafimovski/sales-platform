using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions.Auth;
using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Application.Leads.Commands;

namespace SalesPlatform.Application.Leads.Handlers
{
    public class DeleteLeadHandler(
        ILogger<DeleteLeadHandler> logger,
        ICurrentUser currentUser,
        IUnitOfWork unitOfWork,
        IRepository repository
    ) : ICommandHandler<DeleteLeadCommand>
    {
        public async Task Handle(DeleteLeadCommand command, CancellationToken cancellationToken)
        {
            LeadGuards.EnsureCanDelete(currentUser);

            await unitOfWork.BeginTransactionAsync(cancellationToken);
            try
            {
                var affectedRows = await repository.Leads.Delete(command.Id, cancellationToken);
                if (affectedRows <= 0)
                {
                    throw new NotFoundException($"Lead with Id = {command.Id} not found");
                }

                var deletedFollowUps = await repository.FollowUps.DeleteByLeadId(
                    command.Id,
                    cancellationToken
                );

                var deletedOrders = await repository.Orders.DeleteByLeadId(
                    command.Id,
                    cancellationToken
                );

                await unitOfWork.CommitAsync(cancellationToken);

                logger.LogInformation(
                    "Lead {LeadId} deleted by employee {EmployeeId}. FollowUps={FollowUpCount}, Orders={OrderCount}",
                    command.Id,
                    currentUser.EmployeeId,
                    deletedFollowUps,
                    deletedOrders
                );
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "DeleteLead {LeadId} unsuccessful", command.Id);

                await unitOfWork.RollbackAsync();

                throw;
            }
        }
    }
}
