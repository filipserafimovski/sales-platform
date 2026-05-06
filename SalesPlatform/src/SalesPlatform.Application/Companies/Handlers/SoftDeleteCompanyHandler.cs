using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions.Auth;
using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.Common;
using SalesPlatform.Application.Companies.Commands;
using SalesPlatform.Application.Exceptions;

namespace SalesPlatform.Application.Companies.Handlers
{
    public class SoftDeleteCompanyHandler(
        ILogger<SoftDeleteCompanyHandler> logger,
        ICurrentUser currentUser,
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
                }

                await unitOfWork.CommitAsync(cancellationToken);

                logger.LogInformation(
                    "Company {CompanyId} deleted by employee {EmployeeId}. Contacts={ContactCount}, Leads={LeadCount}, FollowUps={FollowUpCount}, Orders={OrderCount}",
                    command.Id,
                    currentUser.EmployeeId,
                    contactIds.Count,
                    deletedLeads,
                    deletedFollowUps,
                    deletedOrders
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
