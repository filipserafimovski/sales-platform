using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions.Auth;
using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Application.Leads.Commands;
using SalesPlatform.Application.Leads.Rules;
using SalesPlatform.Domain.Enums;

namespace SalesPlatform.Application.Leads.Handlers
{
    public class UpdateLeadStatusHandler(
        ILogger<UpdateLeadStatusHandler> logger,
        ICurrentUser currentUser,
        IRepository repository
    ) : ICommandHandler<UpdateLeadStatusCommand>
    {
        public async Task Handle(
            UpdateLeadStatusCommand command,
            CancellationToken cancellationToken
        )
        {
            var lead =
                await repository.Leads.GetById(command.Id, cancellationToken)
                ?? throw new NotFoundException($"Lead with Id = {command.Id} not found");

            if (
                currentUser.Role != EmployeeRole.SalesManager
                || !await repository.Employees.IsManagedBy(
                    lead.SalesRepId,
                    currentUser.EmployeeId,
                    cancellationToken
                )
            )
            {
                LeadGuards.EnsureCanUpdateLeadStatus(currentUser, lead);
            }

            if (!LeadTransitionMap.CanTransition(lead.Status, command.Status))
            {
                throw new InvalidOperationException(
                    $"Invalid status transition from {lead.Status} to {command.Status}"
                );
            }

            logger.LogInformation(
                "Lead {Id}'s status updated to {Status} by employee {EmployeeId}",
                command.Id,
                command.Status,
                currentUser.EmployeeId
            );

            await repository.Leads.UpdateStatus(command.Id, command.Status, cancellationToken);
        }
    }
}
