using SalesPlatform.Domain.Repositories;
using SalesPlatform.Application.Lead.Rules;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Lead.Commands;

namespace SalesPlatform.Application.Lead.Handlers
{
    public class UpdateLeadStatusHandler(ICurrentUser currentUser, ILeadRepository repo)
    {
        private readonly ICurrentUser _currentUser = currentUser;
        private readonly ILeadRepository _repo = repo;

        public async Task Handle(UpdateLeadStatusCommand command)
        {
            var lead = await _repo.GetById(command.Id) 
                ?? throw new InvalidOperationException($"Lead with Id={command.Id} not found");

            LeadGuards.EnsureCanUpdateLeadStatus(_currentUser, lead);

            if (!LeadTransitionMap.CanTransition(lead.Status, command.Status))
            {
                throw new InvalidOperationException(
                    $"Invalid status transition from {lead.Status} to {command.Status}"
                );
            }

            await _repo.UpdateStatus(command.Id, command.Status);
        }
    }
}
