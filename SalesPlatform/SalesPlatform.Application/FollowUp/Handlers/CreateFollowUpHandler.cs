using SalesPlatform.Domain.Repositories;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Exceptions;
using Entities = SalesPlatform.Domain.Entities;
using SalesPlatform.Application.FollowUp.Commands;
using SalesPlatform.Domain.Enums;

namespace SalesPlatform.Application.FollowUp.Handlers;

public class CreateFollowUpHandler(
    ICurrentUser currentUser, 
    IFollowUpRepository repo,
    ILeadRepository leadRepo
) : ICommandHandler<CreateFollowUpCommand, long>
{
    public async Task<long> Handle(CreateFollowUpCommand command)
    {
        FollowUpGuards.EnsureCanCreate(currentUser);

        var lead = await leadRepo.GetById(command.LeadId)
            ?? throw new NotFoundException($"Lead with Id = {command.LeadId} not found");

        if (lead.Status is LeadStatus.Won or LeadStatus.Lost)
        {
            throw new InvalidOperationException(
                "Cannot create followUp for closed lead"
            );
        }

        var followUp = new Entities.FollowUp
        {
            LeadId = lead.Id,
            AssignedTo = command.AssignedTo,
            DueAt = command.DueAt,
            Notes = command.Notes,
            CompletedAt = null,
            CreatedAt = DateTime.UtcNow
        };

        return await repo.Create(followUp);
    }
}
