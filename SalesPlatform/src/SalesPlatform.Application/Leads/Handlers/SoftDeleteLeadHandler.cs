using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions.Auth;
using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.Common;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Application.Leads.Commands;

namespace SalesPlatform.Application.Leads.Handlers
{
    public class SoftDeleteLeadHandler(
        ILogger<SoftDeleteLeadHandler> logger,
        ICurrentUser currentUser,
        IUnitOfWork unitOfWork,
        IRepository repository
    ) : ICommandHandler<SoftDeleteLeadCommand>
    {
        public async Task Handle(SoftDeleteLeadCommand command, CancellationToken cancellationToken)
        {
            LeadGuards.EnsureCanDelete(currentUser);

            await unitOfWork.BeginTransactionAsync(cancellationToken);
            try
            {
                var affectedRows = await repository.Leads.SoftDelete(command.Id, cancellationToken);
                if (affectedRows <= 0)
                {
                    throw new NotFoundException($"Lead with Id = {command.Id} not found");
                }

                var deleteResult = await HandlerHelpers.SoftDeleteLeadGraph(
                    repository,
                    command.Id,
                    cancellationToken
                );

                await unitOfWork.CommitAsync(cancellationToken);

                logger.LogInformation(
                    "Lead {LeadId} deleted by employee {EmployeeId}. FollowUps={FollowUpCount}, Orders={OrderCount}",
                    command.Id,
                    currentUser.EmployeeId,
                    deleteResult.FollowUps,
                    deleteResult.Orders
                );
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "SoftDeleteLead {LeadId} unsuccessful", command.Id);

                await unitOfWork.RollbackAsync();

                throw;
            }
        }
    }
}
