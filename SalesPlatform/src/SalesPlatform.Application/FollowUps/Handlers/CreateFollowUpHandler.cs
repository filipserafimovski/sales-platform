using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Application.FollowUps.Commands;
using SalesPlatform.Application.Repositories;
using SalesPlatform.Domain.Entities;
using SalesPlatform.Domain.Enums;

namespace SalesPlatform.Application.FollowUps.Handlers;

public class CreateFollowUpHandler(
    ILogger<CreateFollowUpHandler> logger,
    ICurrentUser currentUser,
    IFollowUpRepository repo,
    ILeadRepository leadRepo
) : ICommandHandler<CreateFollowUpCommand, long>
{
    public async Task<long> Handle(
        CreateFollowUpCommand command,
        CancellationToken cancellationToken
    )
    {
        FollowUpGuards.EnsureCanCreate(currentUser);

        var lead =
            await leadRepo.GetById(command.LeadId, cancellationToken)
            ?? throw new NotFoundException($"Lead with Id = {command.LeadId} not found");

        if (lead.Status is LeadStatus.Won or LeadStatus.Lost)
        {
            throw new InvalidOperationException("Cannot create followUp for closed lead");
        }

        var followUp = new FollowUp
        {
            LeadId = lead.Id,
            AssignedTo = command.AssignedTo,
            DueAt = command.DueAt,
            Notes = command.Notes,
            CompletedAt = null,
            CreatedAt = DateTime.UtcNow,
        };

        logger.LogInformation(
            "{CurrentUserId} created follow-up for lead {LeadId}, assigned to {EmployeeId}",
            currentUser.EmployeeId,
            lead.Id,
            command.AssignedTo
        );
        return await repo.Create(followUp, cancellationToken);
    }
}
