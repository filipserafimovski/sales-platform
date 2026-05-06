using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions.Auth;
using SalesPlatform.Application.Abstractions.Caching;
using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.Common;
using SalesPlatform.Application.Companies.Commands;
using SalesPlatform.Application.Exceptions;

namespace SalesPlatform.Application.Companies.Handlers
{
    public class HardDeleteCompanyHandler(
        ILogger<HardDeleteCompanyHandler> logger,
        ICurrentUser currentUser,
        ICache cache,
        IUnitOfWork unitOfWork,
        IRepository repository
    ) : ICommandHandler<HardDeleteCompanyCommand>
    {
        public async Task Handle(
            HardDeleteCompanyCommand command,
            CancellationToken cancellationToken
        )
        {
            CompanyGuards.EnsureCanDelete(currentUser);

            await unitOfWork.BeginTransactionAsync(cancellationToken);
            try
            {
                var company =
                    await repository.Companies.GetById(
                        command.Id,
                        cancellationToken,
                        deletedOnly: true
                    )
                    ?? throw new NotFoundException(
                        $"Deleted company with Id = {command.Id} not found"
                    );

                var deleteResult = await HandlerHelpers.HardDeleteCompanyGraph(
                    repository,
                    company.Id,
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
                    "Company {CompanyId} hard deleted by employee {EmployeeId}. Contacts={ContactCount}, Leads={LeadCount}, FollowUps={FollowUpCount}, Orders={OrderCount}, OrderItems={OrderItemCount}, NoCallListEntries={NoCallListEntryCount}",
                    command.Id,
                    currentUser.EmployeeId,
                    deleteResult.Contacts,
                    deleteResult.Leads,
                    deleteResult.FollowUps,
                    deleteResult.Orders,
                    deleteResult.OrderItems,
                    deleteResult.NoCallListEntries
                );
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "HardDeleteCompany {CompanyId} unsuccessful", command.Id);

                await unitOfWork.RollbackAsync();

                throw;
            }
        }
    }
}
