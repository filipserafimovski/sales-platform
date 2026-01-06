using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.FollowUp.Commands;
using SalesPlatform.Domain.Repositories;
using Entities = SalesPlatform.Domain.Entities;
using Enums = SalesPlatform.Domain.Enums;

namespace SalesPlatform.Application.FollowUp.Handlers;

public class CreateFollowUpHandler(ICurrentUser currentUser, IFollowUpRepository repo)
{
    private readonly ICurrentUser _currentUser = currentUser;
    private readonly IFollowUpRepository _repo = repo;

    public async Task<long> Handle(CreateFollowUpCommand command)
    {
        // RBAC placeholder, will revisit later
        if (
            _currentUser.Role != Enums.EmployeeRole.SalesRep &&
            _currentUser.Role != Enums.EmployeeRole.SalesManager
        )
        {
            throw new UnauthorizedAccessException("User cannot create follow-ups.");
        }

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
