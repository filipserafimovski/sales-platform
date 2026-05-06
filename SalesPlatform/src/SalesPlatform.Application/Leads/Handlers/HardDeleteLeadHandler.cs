using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions.Auth;
using SalesPlatform.Application.Abstractions.Caching;
using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.Common;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Application.Leads.Commands;

namespace SalesPlatform.Application.Leads.Handlers
{
    public class HardDeleteLeadHandler(
        ILogger<HardDeleteLeadHandler> logger,
        ICurrentUser currentUser,
        ICache cache,
        IUnitOfWork unitOfWork,
        IRepository repository
    ) : ICommandHandler<HardDeleteLeadCommand>
    {
        public async Task Handle(HardDeleteLeadCommand command, CancellationToken cancellationToken)
        {
            LeadGuards.EnsureCanDelete(currentUser);

            await unitOfWork.BeginTransactionAsync(cancellationToken);
            try
            {
                var lead =
                    await repository.Leads.GetById(command.Id, cancellationToken, deletedOnly: true)
                    ?? throw new NotFoundException(
                        $"Deleted lead with Id = {command.Id} not found"
                    );

                var deleteResult = await HandlerHelpers.HardDeleteLeadGraph(
                    repository,
                    lead.Id,
                    cancellationToken
                );

                await unitOfWork.CommitAsync(cancellationToken);

                await HandlerHelpers.InvalidateAffectedCaches(
                    cache,
                    repository,
                    noCallListEntries: 0,
                    cancellationToken
                );

                logger.LogInformation(
                    "Lead {LeadId} hard deleted by employee {EmployeeId}. FollowUps={FollowUpCount}, Orders={OrderCount}, OrderItems={OrderItemCount}",
                    command.Id,
                    currentUser.EmployeeId,
                    deleteResult.FollowUps,
                    deleteResult.Orders,
                    deleteResult.OrderItems
                );
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "HardDeleteLead {LeadId} unsuccessful", command.Id);

                await unitOfWork.RollbackAsync();

                throw;
            }
        }
    }
}
