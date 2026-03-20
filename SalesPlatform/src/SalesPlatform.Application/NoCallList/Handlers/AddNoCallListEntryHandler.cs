using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.NoCallList.Commands;
using SalesPlatform.Application.Repositories;
using SalesPlatform.Domain.Validation;

namespace SalesPlatform.Application.NoCallList.Handlers
{
    public class AddNoCallListEntryHandler(
        ILogger<AddNoCallListEntryHandler> logger,
        ICurrentUser currentUser,
        INoCallListRepository repo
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

                return await repo.AddContactEntry(
                    command.ContactId.Value,
                    command.Reason,
                    currentUser.EmployeeId,
                    cancellationToken
                );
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

            return await repo.AddCompanyEntry(
                command.CompanyId.Value,
                command.Reason,
                currentUser.EmployeeId,
                cancellationToken
            );
        }
    }
}
