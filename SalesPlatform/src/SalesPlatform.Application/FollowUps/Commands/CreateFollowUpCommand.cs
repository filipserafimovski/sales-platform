using SalesPlatform.Application.Abstractions;

namespace SalesPlatform.Application.FollowUps.Commands
{
    public record CreateFollowUpCommand(long LeadId, long AssignedTo, DateTime DueAt, string? Notes)
        : ICommand<long>;
}
