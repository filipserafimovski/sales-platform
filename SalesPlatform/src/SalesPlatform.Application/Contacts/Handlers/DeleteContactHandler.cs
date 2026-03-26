using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Contacts.Commands;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Application.Repositories;

namespace SalesPlatform.Application.Contacts.Handlers
{
    public class DeleteContactHandler(
        ILogger<DeleteContactHandler> logger,
        ICurrentUser currentUser,
        IRepository repository
    ) : ICommandHandler<DeleteContactCommand>
    {
        public async Task Handle(DeleteContactCommand command, CancellationToken cancellationToken)
        {
            ContactGuards.EnsureCanDelete(currentUser);

            var affectedRows = await repository.Contacts.Delete(command.Id, cancellationToken);
            if (affectedRows <= 0)
            {
                throw new NotFoundException($"Contact with Id = {command.Id} not found");
            }

            logger.LogInformation(
                "Contact {ContactId} deleted by employee {EmployeeId}",
                command.Id,
                currentUser.EmployeeId
            );
        }
    }
}
