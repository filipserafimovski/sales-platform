using SalesPlatform.Application.Abstractions;

namespace SalesPlatform.Application.FollowUps.Commands
{
    public record UpdateFollowUpCommand(long Id, DateTime DueAt, string? Notes = null) : ICommand;
}
