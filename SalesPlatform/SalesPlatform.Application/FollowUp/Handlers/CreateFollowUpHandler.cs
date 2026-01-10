using SalesPlatform.Domain.Repositories;
using SalesPlatform.Application.Abstractions;
using Entities = SalesPlatform.Domain.Entities;
using SalesPlatform.Application.FollowUp.Commands;

namespace SalesPlatform.Application.FollowUp.Handlers;

public class CreateFollowUpHandler(
    ICurrentUser currentUser, 
    IFollowUpRepository repo,
    ILeadRepository leadRepo
)
{
    private readonly ICurrentUser _currentUser = currentUser;
    private readonly IFollowUpRepository _repo = repo;
    private readonly ILeadRepository _leadRepo = leadRepo;

    public async Task<long> Handle(CreateFollowUpCommand command)
    {
        FollowUpGuards.EnsureCanCreate(_currentUser);

        var lead = await _leadRepo.GetById(command.LeadId)
            ?? throw new InvalidOperationException("Lead not found");

        var followUp = new Entities.FollowUp
        {
            LeadId = lead.Id,
            AssignedTo = command.AssignedTo,
            DueAt = command.DueAt,
            Notes = command.Notes,
            CompletedAt = null,
            CreatedAt = DateTime.UtcNow
        };

        return await _repo.Create(followUp);
    }
}
