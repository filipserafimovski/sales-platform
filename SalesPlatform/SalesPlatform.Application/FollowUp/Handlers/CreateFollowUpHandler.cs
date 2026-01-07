using SalesPlatform.Domain.Repositories;
using SalesPlatform.Application.Abstractions;
using Entities = SalesPlatform.Domain.Entities;
using SalesPlatform.Application.FollowUp.Commands;

namespace SalesPlatform.Application.FollowUp.Handlers;

public class CreateFollowUpHandler(ICurrentUser currentUser, IFollowUpRepository repo)
{
    private readonly ICurrentUser _currentUser = currentUser;
    private readonly IFollowUpRepository _repo = repo;

    public async Task<long> Handle(CreateFollowUpCommand command)
    {
        FollowUpGuards.EnsureCanCreate(_currentUser);

        var followUp = new Entities.FollowUp
        {
            LeadId = command.LeadId,
            AssignedTo = command.AssignedTo,
            DueAt = command.DueAt,
            Notes = command.Notes,
            CompletedAt = null,
            CreatedAt = DateTime.UtcNow
        };

        return await _repo.Create(followUp);
    }
}
