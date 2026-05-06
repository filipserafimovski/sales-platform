using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions.Auth;
using SalesPlatform.Application.Abstractions.Caching;
using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.Common;
using SalesPlatform.Application.Common.Caching;
using SalesPlatform.Application.Companies.Commands;
using SalesPlatform.Application.Exceptions;

namespace SalesPlatform.Application.Companies.Handlers
{
    public class SoftDeleteCompanyHandler(
        ILogger<SoftDeleteCompanyHandler> logger,
        ICurrentUser currentUser,
        ICache cache,
        IUnitOfWork unitOfWork,
        IRepository repository
    ) : ICommandHandler<SoftDeleteCompanyCommand>
    {
        public async Task Handle(
            SoftDeleteCompanyCommand command,
            CancellationToken cancellationToken
        )
        {
            CompanyGuards.EnsureCanDelete(currentUser);

            await unitOfWork.BeginTransactionAsync(cancellationToken);
            try
            {
                var contactIds = await repository.Contacts.GetIdsByCompanyId(
                    command.Id,
                    cancellationToken
                );

                var affectedRows = await repository.Companies.SoftDelete(
                    command.Id,
                    cancellationToken
                );
                if (affectedRows <= 0)
                {
                    throw new NotFoundException($"Company with Id = {command.Id} not found");
                }

                var deletedNoCallListEntries = await repository.NoCallList.HardDeleteByCompanyId(
                    command.Id,
                    cancellationToken
                );
                var deletedLeads = 0;
                var deletedFollowUps = 0;
                var deletedOrders = 0;
                foreach (var contactId in contactIds)
                {
                    var deleteResult = await HandlerHelpers.SoftDeleteContactGraph(
                        repository,
                        contactId,
                        cancellationToken
                    );
                    deletedLeads += deleteResult.Leads;
                    deletedFollowUps += deleteResult.FollowUps;
                    deletedOrders += deleteResult.Orders;
                    deletedNoCallListEntries += deleteResult.NoCallListEntries;
                }

                await unitOfWork.CommitAsync(cancellationToken);
                if (deletedNoCallListEntries > 0)
                {
                    await cache.RemoveByPrefixAsync(CacheKeys.NoCallList, cancellationToken);
                }

                logger.LogInformation(
                    "Company {CompanyId} deleted by employee {EmployeeId}. Contacts={ContactCount}, Leads={LeadCount}, FollowUps={FollowUpCount}, Orders={OrderCount}, NoCallListEntries={NoCallListEntryCount}",
                    command.Id,
                    currentUser.EmployeeId,
                    contactIds.Count,
                    deletedLeads,
                    deletedFollowUps,
                    deletedOrders,
                    deletedNoCallListEntries
                );
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "SoftDeleteCompany {CompanyId} unsuccessful", command.Id);

                await unitOfWork.RollbackAsync();

                throw;
            }
        }
    }
}
