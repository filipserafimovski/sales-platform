using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Application.Lead.Commands;
using SalesPlatform.Application.Lead.Rules;
using SalesPlatform.Domain.Repositories;

namespace SalesPlatform.Application.Lead.Handlers
{
    public class UpdateLeadStatusHandler(ICurrentUser currentUser, ILeadRepository repo)
        : ICommandHandler<UpdateLeadStatusCommand>
    {
        public async Task Handle(UpdateLeadStatusCommand command)
        {
            var lead =
                await repo.GetById(command.Id)
                ?? throw new NotFoundException($"Lead with Id = {command.Id} not found");

            LeadGuards.EnsureCanUpdateLeadStatus(currentUser, lead);

            if (!LeadTransitionMap.CanTransition(lead.Status, command.Status))
            {
                throw new InvalidOperationException(
                    $"Invalid status transition from {lead.Status} to {command.Status}"
                );
            }

            await repo.UpdateStatus(command.Id, command.Status);
        }
    }
}
