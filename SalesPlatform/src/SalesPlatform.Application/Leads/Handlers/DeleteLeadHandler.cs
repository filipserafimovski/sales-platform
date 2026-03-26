using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Application.Leads.Commands;
using SalesPlatform.Application.Repositories;

namespace SalesPlatform.Application.Leads.Handlers
{
    public class DeleteLeadHandler(
        ILogger<DeleteLeadHandler> logger,
        ICurrentUser currentUser,
        IRepository repository
    ) : ICommandHandler<DeleteLeadCommand>
    {
        public async Task Handle(DeleteLeadCommand command, CancellationToken cancellationToken)
        {
            LeadGuards.EnsureCanDelete(currentUser);

            var affectedRows = await repository.Leads.Delete(command.Id, cancellationToken);
            if (affectedRows <= 0)
            {
                throw new NotFoundException($"Lead with Id = {command.Id} not found");
            }

            logger.LogInformation(
                "Lead {LeadId} deleted by employee {EmployeeId}",
                command.Id,
                currentUser.EmployeeId
            );
        }
    }
}
