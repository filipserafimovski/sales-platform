using SalesPlatform.Application.Abstractions.CQRS;

namespace SalesPlatform.Application.FollowUps.Commands
{
    public record UpdateFollowUpCommand(long Id, DateTime DueAt, string? Notes = null) : ICommand;
}
