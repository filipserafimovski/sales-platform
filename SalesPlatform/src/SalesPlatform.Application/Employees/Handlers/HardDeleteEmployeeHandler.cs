using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions.Auth;
using SalesPlatform.Application.Abstractions.Caching;
using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.Common;
using SalesPlatform.Application.Common.Caching;
using SalesPlatform.Application.Employees.Commands;
using SalesPlatform.Application.Exceptions;

namespace SalesPlatform.Application.Employees.Handlers
{
    public class HardDeleteEmployeeHandler(
        ILogger<HardDeleteEmployeeHandler> logger,
        ICurrentUser currentUser,
        IUnitOfWork unitOfWork,
        IRepository repository,
        ICache cache
    ) : ICommandHandler<HardDeleteEmployeeCommand>
    {
        public async Task Handle(
            HardDeleteEmployeeCommand command,
            CancellationToken cancellationToken
        )
        {
            EmployeeGuards.EnsureCanDelete(currentUser);

            if (command.Id == currentUser.EmployeeId)
            {
                throw new BusinessRuleException(
                    "You cannot hard delete your own employee account."
                );
            }

            await unitOfWork.BeginTransactionAsync(cancellationToken);
            try
            {
                var employee =
                    await repository.Employees.GetInactiveById(command.Id, cancellationToken)
                    ?? throw new NotFoundException(
                        $"Inactive employee with Id = {command.Id} not found"
                    );

                var assignedEmployeeCount = await repository.Employees.CountAssignedEmployees(
                    employee.Id,
                    cancellationToken
                );
                if (assignedEmployeeCount > 0)
                {
                    throw new BusinessRuleException(
                        $"Employee cannot be hard deleted while {assignedEmployeeCount} employee(s) still report to them."
                    );
                }

                var deleteResult = await repository.Employees.HardDeleteOperationalReferences(
                    employee.Id,
                    cancellationToken
                );

                var affectedRows = await repository.Employees.HardDelete(
                    employee.Id,
                    cancellationToken
                );
                if (affectedRows <= 0)
                {
                    throw new NotFoundException(
                        $"Inactive employee with Id = {employee.Id} not found"
                    );
                }

                await unitOfWork.CommitAsync(cancellationToken);

                await InvalidateAffectedCaches(employee.ManagerId, cancellationToken);

                logger.LogInformation(
                    "Employee {EmployeeId} hard deleted inactive employee {TargetEmployeeId}."
                        + "\n\tNCL={NoCallListCount},"
                        + "\n\tReports={ReportCount},"
                        + "\n\tLeaderboard={LeaderboardCount},"
                        + "\n\tDetachedOrders={DetachedOrderCount},"
                        + "\n\tOrderItems={OrderItemCount},"
                        + "\n\tOrders={OrderCount},"
                        + "\n\tFollowUps={FollowUpCount},"
                        + "\n\tLeads={LeadCount},"
                        + "\n\tContacts={ContactCount}",
                    currentUser.EmployeeId,
                    command.Id,
                    deleteResult.NoCallListEntries,
                    deleteResult.ActivityReports,
                    deleteResult.LeaderboardRows,
                    deleteResult.OverseenOrdersDetached,
                    deleteResult.OrderItems,
                    deleteResult.Orders,
                    deleteResult.FollowUps,
                    deleteResult.Leads,
                    deleteResult.Contacts
                );
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "HardDeleteEmployee {EmployeeId} unsuccessful", command.Id);

                await unitOfWork.RollbackAsync();

                throw;
            }
        }

        private async Task InvalidateAffectedCaches(
            long? managerId,
            CancellationToken cancellationToken
        )
        {
            await HandlerHelpers.InvalidateCachedEmployeeCollections(
                cache,
                cancellationToken,
                managerId is not null ? [managerId.Value] : [],
                true
            );
            await cache.RemoveByPrefixAsync(CacheKeys.NoCallList, cancellationToken);
            await cache.RemoveByPrefixAsync(
                CacheKeys.Analytics.RevenueBySalesRepPrefix(),
                cancellationToken
            );
            await cache.RemoveByPrefixAsync(
                CacheKeys.Analytics.RevenueBySalesManagerPrefix(null),
                cancellationToken
            );
            await cache.RemoveByPrefixAsync(
                CacheKeys.Analytics.RevenueByCompanyPrefix(),
                cancellationToken
            );
            await cache.RemoveByPrefixAsync(
                CacheKeys.Analytics.RevenueByIndustryPrefix(),
                cancellationToken
            );
        }
    }
}
