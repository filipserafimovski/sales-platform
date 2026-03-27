using SalesPlatform.Application.Abstractions.CQRS;

namespace SalesPlatform.Application.FollowUps.Commands
{
    public record CreateFollowUpCommand(long LeadId, long AssignedTo, DateTime DueAt, string? Notes)
        : ICommand<long>;
}
