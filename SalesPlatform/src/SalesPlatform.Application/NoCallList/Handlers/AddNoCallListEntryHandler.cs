using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions.Auth;
using SalesPlatform.Application.Abstractions.Caching;
using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.Common.Caching;
using SalesPlatform.Application.NoCallList.Commands;
using SalesPlatform.Domain.Validation;

namespace SalesPlatform.Application.NoCallList.Handlers
{
    public class AddNoCallListEntryHandler(
        ILogger<AddNoCallListEntryHandler> logger,
        ICurrentUser currentUser,
        IRepository repository,
        ICache cache
    ) : ICommandHandler<AddNoCallListEntryCommand, long>
    {
        public async Task<long> Handle(
            AddNoCallListEntryCommand command,
            CancellationToken cancellationToken
        )
        {
            NoCallListEntryValidator.Validate(command.ContactId, command.CompanyId, command.Reason);

            if (command.ContactId.HasValue)
            {
                logger.LogInformation(
                    "Employee {EmployeeId} is adding Contact {ContactId} to No-Call-List",
                    currentUser.EmployeeId,
                    command.ContactId
                );

                var contactEntryId = await repository.NoCallList.AddContactEntry(
                    command.ContactId.Value,
                    command.Reason,
                    currentUser.EmployeeId,
                    cancellationToken
                );

                await cache.RemoveByPrefixAsync(CacheKeys.NoCallList, cancellationToken);

                return contactEntryId;
            }

            if (!command.CompanyId.HasValue)
            {
                throw new InvalidOperationException(
                    "Either ContactId or CompanyId must be provided"
                );
            }

            logger.LogInformation(
                "Employee {EmployeeId} is adding Company {CompanyId} to No-Call-List",
                currentUser.EmployeeId,
                command.CompanyId
            );

            var companyEntryId = await repository.NoCallList.AddCompanyEntry(
                command.CompanyId.Value,
                command.Reason,
                currentUser.EmployeeId,
                cancellationToken
            );

            await cache.RemoveByPrefixAsync(CacheKeys.NoCallList, cancellationToken);

            return companyEntryId;
        }
    }
}
