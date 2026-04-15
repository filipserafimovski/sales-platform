using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions.Auth;
using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Application.FollowUps.Commands;
using SalesPlatform.Domain.Entities;
using SalesPlatform.Domain.Enums;

namespace SalesPlatform.Application.FollowUps.Handlers;

public class CreateFollowUpHandler(
    ILogger<CreateFollowUpHandler> logger,
    ICurrentUser currentUser,
    IRepository repository
) : ICommandHandler<CreateFollowUpCommand, long>
{
    public async Task<long> Handle(
        CreateFollowUpCommand command,
        CancellationToken cancellationToken
    )
    {
        FollowUpGuards.EnsureCanCreate(currentUser);

        var lead =
            await repository.Leads.GetById(command.LeadId, cancellationToken)
            ?? throw new NotFoundException($"Lead with Id = {command.LeadId} not found");

        if (lead.Status is LeadStatus.Won or LeadStatus.Lost)
        {
            throw new InvalidOperationException("Cannot create followUp for closed lead");
        }

        await EnsureAssigneeIsAllowed(lead, command.AssignedTo, cancellationToken);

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
        return await repository.FollowUps.Create(followUp, cancellationToken);
    }

    private async Task EnsureAssigneeIsAllowed(
        Lead lead,
        long assignedTo,
        CancellationToken cancellationToken
    )
    {
        var assignee =
            await repository.Employees.GetById(assignedTo, cancellationToken)
            ?? throw new NotFoundException($"Employee with Id = {assignedTo} not found");

        if (assignee.Role != EmployeeRole.SalesRep)
        {
            throw new BusinessRuleException("Follow-ups can only be assigned to sales reps.");
        }

        var leadOwner =
            await repository.Employees.GetById(lead.SalesRepId, cancellationToken)
            ?? throw new NotFoundException($"SalesRep with Id = {lead.SalesRepId} not found");

        var isLeadOwner = assignee.Id == leadOwner.Id;
        var isTeammate =
            leadOwner.ManagerId.HasValue
            && assignee.ManagerId.HasValue
            && leadOwner.ManagerId.Value == assignee.ManagerId.Value;

        if (!isLeadOwner && !isTeammate)
        {
            throw new BusinessRuleException(
                "Follow-up assignee must be the lead owner or a teammate."
            );
        }
    }
}
